import { publicAccessToken } from "./mapbox-config.js";

const sdkUrl = "https://api.mapbox.com/mapbox-gl-js/v3.36.0";
let sdkLoading;

function loadAsset(element) {
    return new Promise((resolve, reject) => {
        const fail = () => {
            clearTimeout(timeout);
            element.remove();
            reject(new Error("Mapbox resources could not be loaded."));
        };
        const timeout = setTimeout(fail, 15000);
        element.onload = () => { clearTimeout(timeout); resolve(); };
        element.onerror = fail;
        document.head.append(element);
    });
}

function loadSdk() {
    if (!sdkLoading) {
        const css = document.createElement("link");
        css.rel = "stylesheet";
        css.href = sdkUrl + "/mapbox-gl.css";
        const script = document.createElement("script");
        script.src = sdkUrl + "/mapbox-gl.js";
        sdkLoading = Promise.all([
            document.querySelector('link[href="' + css.href + '"]') ? undefined : loadAsset(css),
            window.mapboxgl ? undefined : loadAsset(script)
        ]).catch(error => { sdkLoading = undefined; throw error; });
    }
    return sdkLoading;
}

const collection = features => ({ type: "FeatureCollection", features });
const point = (coordinates, properties = {}) => ({
    type: "Feature", properties, geometry: { type: "Point", coordinates }
});
const line = coordinates => ({
    type: "Feature", properties: {}, geometry: { type: "LineString", coordinates }
});

// Mapbox can render an adjacent world copy while the stored GeoJSON stays in WGS84.
function displayPath(coordinates) {
    let previous = coordinates[0][0];
    return coordinates.map(([longitude, latitude]) => {
        previous = longitude + 360 * Math.round((previous - longitude) / 360);
        return [previous, latitude];
    });
}

function savedFeatures(trails) {
    return collection(trails.map(trail => ({
        ...trail, geometry: { ...trail.geometry, coordinates: displayPath(trail.geometry.coordinates) }
    })));
}

function reportFeatures(reports) {
    if (!Array.isArray(reports)) return collection([]);
    return collection(reports.map(r => point([r.longitude, r.latitude], {
        id: r.id,
        title: r.title,
        category: r.category,
        status: r.status,
        summary: r.summary,
        submitted: r.submitted,
        color: r.color || "#d97706",
        detailUrl: r.detailUrl || ""
    })));
}

function addLine(map, id, source, color, width) {
    map.addLayer({
        id, source, type: "line", filter: ["==", ["geometry-type"], "LineString"],
        layout: { "line-cap": "round", "line-join": "round" },
        paint: { "line-color": color, "line-width": width }
    });
}

function addPoints(map, id, source, color, radius) {
    map.addLayer({
        id, source, type: "circle", filter: ["==", ["geometry-type"], "Point"],
        paint: { "circle-color": color, "circle-radius": radius,
            "circle-stroke-width": 2, "circle-stroke-color": "#ffffff" }
    });
}

function waitForStyle(map, signal) {
    return new Promise(resolve => {
        const finish = message => {
            clearTimeout(timer);
            map.off("load", loaded);
            map.off("error", failed);
            signal.removeEventListener("abort", aborted);
            resolve(message);
        };
        const loaded = () => finish(null);
        const failed = event => {
            if ([401, 403].includes(event.error?.status)) {
                finish("Mapbox declined the public token. Check its value and URL restrictions.");
            } else if (!event.sourceId) {
                finish("The terrain map could not load. Check your connection and retry.");
            }
        };
        const aborted = () => finish("Map closed.");
        const timer = setTimeout(() => finish("Map loading timed out. Check your connection and retry."), 15000);
        map.on("load", loaded);
        map.on("error", failed);
        signal.addEventListener("abort", aborted, { once: true });
    });
}

export function createMap(container, receiver) {
    let map, popup, observer;
    let drawing = false, useMetric = false;
    const lifetime = new AbortController();

    function showPopup(lngLat, feature) {
        const body = document.createElement("div");
        if (feature.source === "reports") {
            const title = document.createElement("strong");
            title.textContent = feature.properties.title;
            body.append(title);
            const meta = document.createElement("span");
            meta.textContent = `${feature.properties.category} · ${feature.properties.status} · ${feature.properties.submitted}`;
            body.append(meta);
            if (feature.properties.summary) {
                const summary = document.createElement("span");
                summary.textContent = feature.properties.summary;
                body.append(summary);
            }
            if (feature.properties.detailUrl) {
                const link = document.createElement("a");
                link.href = feature.properties.detailUrl;
                link.textContent = "Open trail & feed";
                body.append(link);
            }
        } else {
            const name = document.createElement("strong");
            name.textContent = feature.properties.name;
            body.append(name);
            if (feature.source === "trailheads" || feature.source === "official-routes") {
                const link = document.createElement("a");
                link.href = "trail/" + encodeURIComponent(feature.properties.id);
                link.textContent = "Trail details";
                body.append(link);
            } else {
                const distance = document.createElement("span");
                const miles = Number(feature.properties.lengthMiles);
                distance.textContent = useMetric ? (miles * 1.609344).toFixed(2) + " km" : miles.toFixed(2) + " mi";
                body.append(distance);
            }
        }
        popup?.remove();
        popup = new mapboxgl.Popup({ className: "trail-map-popup", maxWidth: "240px" })
            .setLngLat(lngLat).setDOMContent(body).addTo(map);
    }

    return {
        async start(trailheads, trails, metric, reports = []) {
            useMetric = metric;
            if (!publicAccessToken.trim().startsWith("pk.")) {
                return "Add your Mapbox public token to wwwroot/mapbox-config.js, then rebuild TrailTrkr.";
            }
            try {
                await loadSdk();
                if (lifetime.signal.aborted) return "Map closed.";
                if (!mapboxgl.supported()) return "This device’s web view needs WebGL 2 to display the map.";

                map = new mapboxgl.Map({
                    container, accessToken: publicAccessToken.trim(),
                    style: "mapbox://styles/mapbox/outdoors-v12",
                    center: [-86.9428, 40.4494], zoom: 13.5, projection: "mercator"
                });
                const error = await waitForStyle(map, lifetime.signal);
                if (error) return error;

                map.addControl(new mapboxgl.NavigationControl(), "top-right");
                map.addControl(new mapboxgl.ScaleControl({ unit: metric ? "metric" : "imperial" }), "bottom-left");
                const heads = trailheads.map(t => point([t.longitude, t.latitude], { id: t.id, name: t.name }));
                const officialRoutes = trailheads
                    .filter(t => Array.isArray(t.routeCoordinates) && t.routeCoordinates.length >= 2)
                    .map(t => ({
                        type: "Feature",
                        properties: { id: t.id, name: t.name },
                        geometry: { type: "LineString", coordinates: displayPath(t.routeCoordinates) }
                    }));
                map.addSource("trailheads", { type: "geojson", data: collection(heads) });
                map.addSource("official-routes", { type: "geojson", data: collection(officialRoutes) });
                map.addSource("saved", { type: "geojson", data: savedFeatures(trails) });
                map.addSource("reports", { type: "geojson", data: reportFeatures(reports) });
                map.addSource("draft", { type: "geojson", data: collection([]) });
                map.addSource("nav-route", { type: "geojson", data: collection([]) });
                map.addSource("recorded-track", { type: "geojson", data: collection([]) });
                map.addSource("user-location", { type: "geojson", data: collection([]) });
                addLine(map, "official-casing", "official-routes", "#ffffff", 6);
                addLine(map, "official-route", "official-routes", "#244d3c", 3.5);
                addLine(map, "saved-casing", "saved", "#ffffff", 7);
                addLine(map, "saved-route", "saved", "#1b684f", 4);
                addPoints(map, "trailheads", "trailheads", "#244d3c", 7);
                map.addLayer({
                    id: "report-points", source: "reports", type: "circle",
                    paint: {
                        "circle-color": ["get", "color"], "circle-radius": 7,
                        "circle-stroke-width": 2, "circle-stroke-color": "#ffffff"
                    }
                });
                addLine(map, "nav-route-casing", "nav-route", "#ffffff", 8);
                addLine(map, "nav-route-line", "nav-route", "#1b684f", 4.5);
                addLine(map, "recorded-track-line", "recorded-track", "#0ea5e9", 3.5);
                addPoints(map, "nav-turn-marker", "nav-route", "#d97706", 7);
                addLine(map, "draft-casing", "draft", "#ffffff", 7);
                addLine(map, "draft-route", "draft", "#b04b10", 4);
                addPoints(map, "waypoints", "draft", "#b04b10", 5);
                map.addLayer({
                    id: "user-location-halo", source: "user-location", type: "circle",
                    paint: { "circle-color": "#2563eb", "circle-radius": 16, "circle-opacity": 0.2 }
                });
                map.addLayer({
                    id: "user-location-dot", source: "user-location", type: "circle",
                    paint: {
                        "circle-color": "#2563eb", "circle-radius": 7,
                        "circle-stroke-width": 2.5, "circle-stroke-color": "#ffffff"
                    }
                });

                map.on("click", event => {
                    if (drawing && receiver) {
                        const { lng, lat } = event.lngLat.wrap();
                        receiver.invokeMethodAsync("AddWaypoint", lng, lat).catch(error => {
                            if (!lifetime.signal.aborted) console.error("Could not place the waypoint.", error);
                        });
                        return;
                    }
                    const { x, y } = event.point;
                    const [hit] = map.queryRenderedFeatures([[x - 6, y - 6], [x + 6, y + 6]],
                        { layers: ["report-points", "trailheads", "official-route", "saved-route"] });
                    if (hit) showPopup(event.lngLat, hit);
                });
                observer = new ResizeObserver(() => map?.resize());
                observer.observe(container);
                requestAnimationFrame(() => map?.resize());
                return null;
            } catch {
                return "Mapbox could not start. Check your connection and retry.";
            }
        },
        setDrawing(enabled) {
            drawing = enabled;
            popup?.remove();
            if (!map) return;
            map.getCanvas().style.cursor = enabled ? "crosshair" : "";
            if (enabled) {
                map.doubleClickZoom.disable();
            } else {
                map.doubleClickZoom.enable();
                map.getSource("draft")?.setData(collection([]));
            }
        },
        setDraft(coordinates) {
            if (!map) return;
            const features = coordinates.map(c => point(c));
            if (coordinates.length >= 2) features.unshift(line(displayPath(coordinates)));
            map.getSource("draft")?.setData(collection(features));
        },
        setSaved(trails) {
            if (!map) return;
            map.getSource("saved")?.setData(savedFeatures(trails));
        },
        setReports(reports) {
            if (!map) return;
            map.getSource("reports")?.setData(reportFeatures(reports));
        },
        setUserLocation(longitude, latitude, follow = false) {
            if (!map) return;
            map.getSource("user-location")?.setData(collection([point([longitude, latitude])]));
            if (follow) {
                map.easeTo({
                    center: [longitude, latitude],
                    zoom: Math.max(map.getZoom(), 15.5),
                    duration: 450
                });
            }
        },
        centerOn(longitude, latitude, zoom = 16) {
            if (!map) return;
            map.easeTo({
                center: [longitude, latitude],
                zoom: Math.max(map.getZoom(), zoom),
                duration: 450
            });
        },
        setNavigationRoute(routeCoordinates, nextTurnCoordinate) {
            if (!map) return;
            const features = [];
            if (routeCoordinates && routeCoordinates.length >= 2) {
                features.push(line(displayPath(routeCoordinates)));
            }
            if (nextTurnCoordinate && nextTurnCoordinate.length >= 2) {
                features.push(point(nextTurnCoordinate));
            }
            map.getSource("nav-route")?.setData(collection(features));
        },
        setRecordedTrack(coordinates) {
            if (!map) return;
            const features = coordinates && coordinates.length >= 2
                ? [line(displayPath(coordinates))]
                : [];
            map.getSource("recorded-track")?.setData(collection(features));
        },
        focusTrail(coordinates) {
            if (coordinates.length === 1) {
                map.jumpTo({ center: coordinates[0], zoom: 15 });
                return;
            }
            const bounds = new mapboxgl.LngLatBounds();
            for (const coordinate of displayPath(coordinates)) bounds.extend(coordinate);
            map.fitBounds(bounds, { padding: 44, maxZoom: 17, duration: 0 });
        },
        dispose() {
            lifetime.abort();
            observer?.disconnect();
            popup?.remove();
            map?.remove();
            map = undefined;
        }
    };
}
