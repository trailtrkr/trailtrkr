// Analysis overview map: trail paths and report locations on a Mapbox outdoors map.
// The same SDK version as the TrailTrkr app, loaded on first use.
const sdkUrl = "https://api.mapbox.com/mapbox-gl-js/v3.36.0";
let sdkLoading;
const maps = new WeakMap();

function loadAsset(element) {
    return new Promise((resolve, reject) => {
        const timeout = setTimeout(() => fail(), 15000);
        const fail = () => { clearTimeout(timeout); element.remove(); reject(new Error("Mapbox could not be loaded.")); };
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

function waitForLoad(map) {
    return new Promise(resolve => {
        const timer = setTimeout(() => resolve("The map timed out loading. Check your connection and reload."), 15000);
        map.once("load", () => { clearTimeout(timer); resolve(null); });
        map.on("error", event => {
            if ([401, 403].includes(event.error?.status)) {
                clearTimeout(timer);
                resolve("Mapbox declined the access token. Check Mapbox:AccessToken.");
            }
        });
    });
}

const collection = features => ({ type: "FeatureCollection", features });
const feature = (geometry, properties) => ({ type: "Feature", geometry, properties });

// Popups are built from text nodes: names and subjects are typed by users.
function popupContent(title, lines) {
    const body = document.createElement("div");
    const heading = document.createElement("strong");
    heading.textContent = title;
    body.append(heading);
    for (const text of lines.filter(Boolean)) {
        const line = document.createElement("div");
        line.textContent = text;
        body.append(line);
    }
    return body;
}

/**
 * Draws the map in container. Returns null when it is showing, or a message saying why not.
 * data: { trails: [{ name, kind, color, path: [[lon, lat]...] | null, trailhead: [lon, lat] | null }],
 *         reports: [{ longitude, latitude, color, title, status, type, submitted }] }
 */
export async function render(container, token, data) {
    if (!token || !token.trim().startsWith("pk.")) {
        return "Add a Mapbox public token as Mapbox:AccessToken in the portal's settings to show the map.";
    }
    try {
        await loadSdk();
    } catch {
        return "Mapbox could not be loaded. Check your connection and reload.";
    }
    if (!mapboxgl.supported()) return "This browser needs WebGL to show the map.";

    dispose(container);
    const map = new mapboxgl.Map({
        container, accessToken: token.trim(), style: "mapbox://styles/mapbox/outdoors-v12",
        center: [-86.4, 40.0], zoom: 6, projection: "mercator"
    });
    maps.set(container, map);
    const error = await waitForLoad(map);
    if (error) return error;

    map.addControl(new mapboxgl.NavigationControl(), "top-right");
    map.addControl(new mapboxgl.ScaleControl({ unit: "imperial" }), "bottom-left");

    const paths = data.trails.filter(t => t.path?.length >= 2)
        .map(t => feature({ type: "LineString", coordinates: t.path }, { name: t.name, kind: t.kind, color: t.color }));
    const heads = data.trails.filter(t => !(t.path?.length >= 2) && t.trailhead)
        .map(t => feature({ type: "Point", coordinates: t.trailhead }, { name: t.name, kind: t.kind, color: t.color }));
    const reports = data.reports.map(r => feature({ type: "Point", coordinates: [r.longitude, r.latitude] }, r));

    map.addSource("trails", { type: "geojson", data: collection(paths) });
    map.addSource("trailheads", { type: "geojson", data: collection(heads) });
    map.addSource("reports", { type: "geojson", data: collection(reports) });
    const round = { "line-cap": "round", "line-join": "round" };
    map.addLayer({ id: "trail-casing", type: "line", source: "trails", layout: round, paint: { "line-color": "#ffffff", "line-width": 7 } });
    map.addLayer({ id: "trail-lines", type: "line", source: "trails", layout: round, paint: { "line-color": ["get", "color"], "line-width": 3.5 } });
    map.addLayer({
        id: "trailhead-points", type: "circle", source: "trailheads",
        paint: { "circle-color": ["get", "color"], "circle-radius": 6, "circle-stroke-width": 2, "circle-stroke-color": "#ffffff" }
    });
    map.addLayer({
        id: "report-points", type: "circle", source: "reports",
        paint: { "circle-color": ["get", "color"], "circle-radius": 7, "circle-stroke-width": 2, "circle-stroke-color": "#ffffff" }
    });

    const popup = new mapboxgl.Popup({ closeButton: false, closeOnClick: false, maxWidth: "260px" });
    const hover = (layer, describe) => {
        map.on("mouseenter", layer, () => { map.getCanvas().style.cursor = "pointer"; });
        map.on("mousemove", layer, event => {
            const props = event.features[0].properties;
            popup.setLngLat(event.lngLat).setDOMContent(describe(props)).addTo(map);
        });
        map.on("mouseleave", layer, () => { map.getCanvas().style.cursor = ""; popup.remove(); });
    };
    hover("report-points", p => popupContent(p.title, [`${p.type} · ${p.status}`, p.submitted]));
    hover("trail-lines", p => popupContent(p.name, [p.kind]));
    hover("trailhead-points", p => popupContent(p.name, [`${p.kind} · trailhead only`]));

    // Frame everything drawn; a single point gets a sensible zoom instead of the closest one.
    const bounds = new mapboxgl.LngLatBounds();
    paths.forEach(f => f.geometry.coordinates.forEach(c => bounds.extend(c)));
    [...heads, ...reports].forEach(f => bounds.extend(f.geometry.coordinates));
    if (!bounds.isEmpty()) map.fitBounds(bounds, { padding: 48, maxZoom: 13, duration: 0 });
    return null;
}

export function dispose(container) {
    maps.get(container)?.remove();
    maps.delete(container);
}
