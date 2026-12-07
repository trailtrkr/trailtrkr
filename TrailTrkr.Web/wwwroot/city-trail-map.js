// Interactive route drawing map for City/Admin official trail creation and editing.
// Uses Mapbox GL JS v3.36.0 (matching analysis-map.js and the mobile app).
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
        const css = Object.assign(document.createElement("link"), { rel: "stylesheet", href: sdkUrl + "/mapbox-gl.css" });
        const script = Object.assign(document.createElement("script"), { src: sdkUrl + "/mapbox-gl.js" });
        sdkLoading = Promise.all([
            document.querySelector(`link[href="${css.href}"]`) ? undefined : loadAsset(css),
            window.mapboxgl ? undefined : loadAsset(script)
        ]).catch(error => { sdkLoading = undefined; throw error; });
    }
    return sdkLoading;
}

function waitForLoad(map, signal) {
    return new Promise(resolve => {
        const finish = msg => {
            clearTimeout(timer);
            map.off("load", loaded);
            map.off("error", failed);
            signal.removeEventListener("abort", aborted);
            resolve(msg);
        };
        const loaded = () => finish(null);
        const failed = event => {
            if ([401, 403].includes(event.error?.status)) {
                finish("Mapbox declined the access token. Check Mapbox:AccessToken.");
            } else if (!event.sourceId) {
                finish("The map could not load. Check your connection and retry.");
            }
        };
        const aborted = () => finish("Map closed.");
        const timer = setTimeout(() => finish("Map loading timed out. Check your connection."), 15000);
        map.on("load", loaded);
        map.on("error", failed);
        signal.addEventListener("abort", aborted, { once: true });
    });
}

const collection = features => ({ type: "FeatureCollection", features });
const pointFeature = (coords, props = {}) => ({ type: "Feature", properties: props, geometry: { type: "Point", coordinates: coords } });
const lineFeature = coords => ({ type: "Feature", properties: {}, geometry: { type: "LineString", coordinates: coords } });

function routeFeatures(coordinates) {
    if (!Array.isArray(coordinates) || coordinates.length === 0) return [];
    const features = coordinates.map((c, idx) => pointFeature(c, { index: idx }));
    if (coordinates.length >= 2) {
        features.unshift(lineFeature(coordinates));
    }
    return features;
}

export function createEditorMap(container, receiver) {
    let map, observer;
    const lifetime = new AbortController();

    return {
        async start(token, initialRoute, initialTrailhead) {
            if (!token || !token.trim().startsWith("pk.")) {
                return "Add a Mapbox public token as Mapbox:AccessToken in the portal's settings to draw trail routes.";
            }
            try {
                await loadSdk();
                if (lifetime.signal.aborted) return "Map closed.";
                if (!mapboxgl.supported()) return "This browser needs WebGL to display the map.";

                const hasHead = Array.isArray(initialTrailhead) && initialTrailhead.length === 2
                    && Number.isFinite(initialTrailhead[0]) && Number.isFinite(initialTrailhead[1]);
                const center = hasHead ? initialTrailhead : [-86.9428, 40.4494];
                const zoom = hasHead ? 14.5 : 12;

                map = new mapboxgl.Map({
                    container,
                    accessToken: token.trim(),
                    style: "mapbox://styles/mapbox/outdoors-v12",
                    center,
                    zoom,
                    projection: "mercator"
                });

                const loadError = await waitForLoad(map, lifetime.signal);
                if (loadError) {
                    map.remove();
                    map = undefined;
                    return loadError;
                }

                map.addControl(new mapboxgl.NavigationControl(), "top-right");
                map.addControl(new mapboxgl.ScaleControl({ unit: "imperial" }), "bottom-left");
                map.getCanvas().style.cursor = "crosshair";

                map.addSource("route", { type: "geojson", data: collection(routeFeatures(initialRoute)) });
                map.addSource("trailhead", {
                    type: "geojson",
                    data: collection(hasHead ? [pointFeature(initialTrailhead)] : [])
                });

                map.addLayer({
                    id: "route-casing",
                    type: "line",
                    source: "route",
                    filter: ["==", ["geometry-type"], "LineString"],
                    layout: { "line-cap": "round", "line-join": "round" },
                    paint: { "line-color": "#ffffff", "line-width": 7 }
                });
                map.addLayer({
                    id: "route-line",
                    type: "line",
                    source: "route",
                    filter: ["==", ["geometry-type"], "LineString"],
                    layout: { "line-cap": "round", "line-join": "round" },
                    paint: { "line-color": "#1b684f", "line-width": 4 }
                });
                map.addLayer({
                    id: "route-points",
                    type: "circle",
                    source: "route",
                    filter: ["==", ["geometry-type"], "Point"],
                    paint: {
                        "circle-color": ["case", ["==", ["get", "index"], 0], "#1b684f", "#b45309"],
                        "circle-radius": 5.5,
                        "circle-stroke-width": 2,
                        "circle-stroke-color": "#ffffff"
                    }
                });
                map.addLayer({
                    id: "trailhead-point",
                    type: "circle",
                    source: "trailhead",
                    paint: {
                        "circle-color": "#244d3c",
                        "circle-radius": 8,
                        "circle-stroke-width": 2.5,
                        "circle-stroke-color": "#ffffff"
                    }
                });

                if (Array.isArray(initialRoute) && initialRoute.length >= 2) {
                    const bounds = new mapboxgl.LngLatBounds();
                    for (const c of initialRoute) bounds.extend(c);
                    map.fitBounds(bounds, { padding: 48, maxZoom: 16, duration: 0 });
                }

                map.on("click", event => {
                    if (lifetime.signal.aborted) return;
                    const { lng, lat } = event.lngLat.wrap();
                    receiver.invokeMethodAsync("AddWaypoint", lng, lat).catch(err => {
                        if (!lifetime.signal.aborted) console.error("Could not add waypoint.", err);
                    });
                });

                observer = new ResizeObserver(() => map?.resize());
                observer.observe(container);
                requestAnimationFrame(() => map?.resize());
                return null;
            } catch {
                return "Mapbox could not start. Check your connection and retry.";
            }
        },
        setRoute(coordinates) {
            map?.getSource("route")?.setData(collection(routeFeatures(coordinates)));
        },
        setTrailhead(lon, lat, centerOnHead = false) {
            if (!map) return;
            const valid = Number.isFinite(lon) && Number.isFinite(lat);
            map.getSource("trailhead")?.setData(collection(valid ? [pointFeature([lon, lat])] : []));
            if (valid && centerOnHead) {
                map.easeTo({ center: [lon, lat], zoom: Math.max(map.getZoom(), 14.5), duration: 400 });
            }
        },
        fitRoute(coordinates) {
            if (!map || !Array.isArray(coordinates) || coordinates.length === 0) return;
            if (coordinates.length === 1) {
                map.easeTo({ center: coordinates[0], zoom: 15, duration: 400 });
                return;
            }
            const bounds = new mapboxgl.LngLatBounds();
            for (const c of coordinates) bounds.extend(c);
            map.fitBounds(bounds, { padding: 48, maxZoom: 16, duration: 400 });
        },
        dispose() {
            lifetime.abort();
            observer?.disconnect();
            map?.remove();
            map = undefined;
        }
    };
}
