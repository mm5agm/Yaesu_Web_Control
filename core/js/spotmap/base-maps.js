// spotmap/base-maps.js - the backgrounds the Spot Map can be drawn on.
//
// All are Esri's public tile services, which need no API key. Each map gives:
//   tiles   the services to load, bottom first, as [service, last zoom that
//           really has tiles]. Past that Leaflet stretches the last one, so
//           zooming in never shows Esri's "Map data not yet available" tile.
//   tone    how to draw on top of it:
//             dark   the original dark grey map: thin lines are enough
//             photo  strong colours: spots and lines get a dark edge
//             light  pale map: a dark edge too, and dark borders and labels
//   night   how dark the night side of the grey line is
//   stateNames  true when the map already names states and provinces itself,
//           so the States button adds only their borders
//   credit  Esri's credit line for it

export const DEFAULT_MAP = 'dark';

export const BASE_MAPS = [
    {
        id: 'dark', name: 'Dark', tone: 'dark', night: 0.55,
        tiles: [['Canvas/World_Dark_Gray_Base', 16], ['Canvas/World_Dark_Gray_Reference', 16]],
        credit: 'Esri',
    },
    {
        id: 'satellite', name: 'Satellite', tone: 'photo', night: 0.5, stateNames: true,
        tiles: [['World_Imagery', 16], ['Reference/World_Boundaries_and_Places', 16]],
        credit: 'Esri, Vantor, Earthstar Geographics, and the GIS User Community',
    },
    {
        id: 'terrain', name: 'Terrain', tone: 'photo', night: 0.45, stateNames: true,
        tiles: [['World_Physical_Map', 8], ['Reference/World_Boundaries_and_Places', 16]],
        credit: 'Esri, US National Park Service',
    },
    {
        id: 'oceans', name: 'Oceans', tone: 'light', night: 0.4,
        tiles: [['Ocean/World_Ocean_Base', 10], ['Ocean/World_Ocean_Reference', 10]],
        credit: 'Esri, Garmin, GEBCO, NOAA NGDC, and other contributors',
    },
    {
        id: 'atlas', name: 'Atlas', tone: 'light', night: 0.4, stateNames: true,
        tiles: [['NatGeo_World_Map', 12]],
        credit: 'National Geographic, Esri, Garmin, HERE, UNEP-WCMC, USGS, NASA, ESA, METI, NRCAN, GEBCO, NOAA',
    },
    {
        id: 'topo', name: 'Topographic', tone: 'light', night: 0.4, stateNames: true,
        tiles: [['World_Topo_Map', 16]],
        credit: 'Esri, HERE, Garmin, USGS, GEBCO, OpenStreetMap contributors',
    },
];

/** The map with this id, or the default for one we don't know. */
export const baseMap = id => BASE_MAPS.find(m => m.id === id) ?? BASE_MAPS.find(m => m.id === DEFAULT_MAP);

export const tileUrl = service =>
    `https://server.arcgisonline.com/ArcGIS/rest/services/${service}/MapServer/tile/{z}/{y}/{x}`;
