window.downloadFile = function (filename, base64) {
    var bytes = Uint8Array.from(atob(base64), function (c) { return c.charCodeAt(0); });
    var blob = new Blob([bytes], { type: 'text/csv;charset=utf-8;' });
    var url = URL.createObjectURL(blob);
    var a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};

window.downloadDataUri = function (filename, dataUri) {
    if (!dataUri) return;
    var a = document.createElement('a');
    a.href = dataUri;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
};

window.printHtml = function (title, htmlContent) {
    try {
        var w = window.open('', '_blank');
        if (!w) return;
        w.document.open();
        w.document.write(
            '<!DOCTYPE html><html><head><title>' + title + '</title>' +
            '<style>body{font-family:Arial,sans-serif;font-size:11px;margin:20px;}' +
            'table{border-collapse:collapse;width:100%;margin-top:10px;}' +
            'th,td{border:1px solid #ccc;padding:6px 8px;text-align:left;}' +
            'th{background:#f5f5f5;}' +
            '.total{font-weight:bold;}</style></head><body>' +
            htmlContent +
            '</body></html>'
        );
        w.document.close();
        setTimeout(function () { w.print(); }, 300);
    } catch (e) {
        // Nunca propagar errores de impresión: la UI (modal/cierre) debe seguir funcionando.
    }
};

window.appInterop = {
    getCurrentPosition: function () {
        return new Promise((resolve, reject) => {
            if (!navigator.geolocation) {
                reject(new Error("Geolocation no soportada"));
                return;
            }
            navigator.geolocation.getCurrentPosition(
                pos => resolve({ lat: pos.coords.latitude, lng: pos.coords.longitude }),
                err => reject(err),
                { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
            );
        });
    },

    initSignaturePad: function (canvasId, dotNetRef) {
        var canvas = document.getElementById(canvasId);
        if (!canvas) return null;
        var ctx = canvas.getContext('2d');
        var drawing = false;
        var lastX = 0;
        var lastY = 0;

        function getPos(e) {
            var rect = canvas.getBoundingClientRect();
            var scaleX = canvas.width / rect.width;
            var scaleY = canvas.height / rect.height;
            var clientX, clientY;
            if (e.touches) {
                clientX = e.touches[0].clientX;
                clientY = e.touches[0].clientY;
            } else {
                clientX = e.clientX;
                clientY = e.clientY;
            }
            return {
                x: (clientX - rect.left) * scaleX,
                y: (clientY - rect.top) * scaleY
            };
        }

        function startDraw(e) {
            e.preventDefault();
            drawing = true;
            var pos = getPos(e);
            lastX = pos.x;
            lastY = pos.y;
        }

        function draw(e) {
            if (!drawing) return;
            e.preventDefault();
            var pos = getPos(e);
            ctx.beginPath();
            ctx.moveTo(lastX, lastY);
            ctx.lineTo(pos.x, pos.y);
            ctx.strokeStyle = '#1a1a2e';
            ctx.lineWidth = 2.5;
            ctx.lineCap = 'round';
            ctx.lineJoin = 'round';
            ctx.stroke();
            lastX = pos.x;
            lastY = pos.y;
        }

        function stopDraw(e) {
            if (drawing) {
                drawing = false;
                if (dotNetRef) {
                    dotNetRef.invokeMethodAsync('OnSignatureChanged');
                }
            }
        }

        canvas.addEventListener('mousedown', startDraw);
        canvas.addEventListener('mousemove', draw);
        canvas.addEventListener('mouseup', stopDraw);
        canvas.addEventListener('mouseleave', stopDraw);
        canvas.addEventListener('touchstart', startDraw, { passive: false });
        canvas.addEventListener('touchmove', draw, { passive: false });
        canvas.addEventListener('touchend', stopDraw);

        return { clear: function () { ctx.clearRect(0, 0, canvas.width, canvas.height); } };
    },

    getSignatureBase64: function (canvasId) {
        var canvas = document.getElementById(canvasId);
        if (!canvas) return '';
        var ctx = canvas.getContext('2d');
        var imageData = ctx.getImageData(0, 0, canvas.width, canvas.height);
        var data = imageData.data;
        for (var i = 3; i < data.length; i += 4) {
            if (data[i] !== 0) return canvas.toDataURL('image/png');
        }
        return '';
    },

    clearCanvas: function (canvasId) {
        var canvas = document.getElementById(canvasId);
        if (!canvas) return;
        var ctx = canvas.getContext('2d');
        ctx.clearRect(0, 0, canvas.width, canvas.height);
    },

    loadSignatureFromBase64: function (canvasId, base64Data) {
        var canvas = document.getElementById(canvasId);
        if (!canvas || !base64Data) return;
        var ctx = canvas.getContext('2d');
        var img = new Image();
        img.onload = function () {
            ctx.clearRect(0, 0, canvas.width, canvas.height);
            ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        };
        img.src = base64Data;
    },

    printIframe: function (iframeId) {
        try {
            var iframe = document.getElementById(iframeId);
            if (!iframe) return;
            var iframeWindow = iframe.contentWindow || iframe.contentDocument;
            if (iframeWindow) {
                iframeWindow.focus();
                iframeWindow.print();
            }
        } catch (e) {
            // Nunca propagar errores de impresión: la UI (modal/cierre) debe seguir funcionando.
        }
    },

    shareViaWebApi: function (title, text, url) {
        try {
            if (!navigator.share) return "unsupported";
            navigator.share({ title: title, text: text, url: url }).catch(function () {});
            return "ok";
        } catch (e) {
            return "error";
        }
    },

    scrollToElement: function (elementId) {
        var el = document.getElementById(elementId);
        if (!el) return;
        el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    },

    openExternalLink: function (url) {
        var win = window.open(url, '_blank');
        if (!win) {
            var a = document.createElement('a');
            a.href = url;
            a.target = '_blank';
            a.rel = 'noopener';
            document.body.appendChild(a);
            a.click();
            a.remove();
        }
    },

    isOnline: function () {
        return typeof navigator !== 'undefined' && typeof navigator.onLine === 'boolean' ? navigator.onLine : true;
    },

    compressImageToSize: function (base64Image, maxBytes, options) {
        options = options || {};
        var maxWidth = options.maxWidth || 1920;
        var maxHeight = options.maxHeight || 1920;
        var mimeType = options.mimeType || 'image/jpeg';
        var minQuality = options.minQuality || 0.3;
        var minDimension = options.minDimension || 640;

        return new Promise(function (resolve, reject) {
            var img = new Image();
            img.onload = function () {
                var width = img.width;
                var height = img.height;

                // Ajustar orientación según EXIF simplificado
                if (width > maxWidth || height > maxHeight) {
                    var ratio = Math.min(maxWidth / width, maxHeight / height);
                    width = Math.floor(width * ratio);
                    height = Math.floor(height * ratio);
                }

                var canvas = document.createElement('canvas');
                var ctx = canvas.getContext('2d');
                canvas.width = width;
                canvas.height = height;
                ctx.fillStyle = '#FFFFFF';
                ctx.fillRect(0, 0, width, height);
                ctx.drawImage(img, 0, 0, width, height);

                var quality = 0.9;
                var lastResult = null;

                function tryCompress() {
                    var result = canvas.toDataURL(mimeType, quality);
                    var payload = result.split(',')[1];
                    var size = (payload.length * 3 / 4) - (payload.endsWith('==') ? 2 : payload.endsWith('=') ? 1 : 0);

                    if (size <= maxBytes || quality <= minQuality || (width <= minDimension && height <= minDimension)) {
                        if (size > maxBytes && lastResult) {
                            resolve(lastResult);
                            return;
                        }
                        resolve({ base64: result, width: width, height: height, size: size });
                        return;
                    }

                    lastResult = { base64: result, width: width, height: height, size: size };
                    quality -= 0.1;
                    if (quality < minQuality) {
                        quality = minQuality;
                        // Reducir dimensiones
                        width = Math.floor(width * 0.85);
                        height = Math.floor(height * 0.85);
                        if (width < minDimension || height < minDimension) {
                            resolve(lastResult);
                            return;
                        }
                        canvas.width = width;
                        canvas.height = height;
                        ctx.fillStyle = '#FFFFFF';
                        ctx.fillRect(0, 0, width, height);
                        ctx.drawImage(img, 0, 0, width, height);
                        quality = 0.9;
                    }
                    setTimeout(tryCompress, 0);
                }

                tryCompress();
            };
            img.onerror = function (err) {
                reject(err);
            };
            img.src = base64Image;
        });
    }
};

window.geoMap = (function () {
    var map = null;
    var marker = null;
    var dotNetRef = null;

    function hasLeaflet() {
        return typeof L !== 'undefined' && typeof L.map === 'function';
    }

    function pinIcon(color) {
        var size = 34;
        var fill = color || '#1976d2';
        var svg = '<svg xmlns="http://www.w3.org/2000/svg" width="' + size + '" height="' + size + '" viewBox="0 0 24 24" style="filter: drop-shadow(0 1px 2px rgba(0,0,0,.4));">' +
            '<path d="M12 1.5C7.6 1.5 4 5.1 4 9.5c0 5.4 7.4 13 8 13s8-7.6 8-13c0-4.4-3.6-8-8-8z" fill="' + fill + '" stroke="#ffffff" stroke-width="1.4"/>' +
            '<circle cx="12" cy="9.5" r="3" fill="#ffffff"/></svg>';
        return L.divIcon({
            html: svg,
            className: 'torre-map-pin',
            iconSize: [size, size],
            iconAnchor: [size / 2, size],
            popupAnchor: [0, -size + 4]
        });
    }

    function dispose() {
        if (map) {
            map.remove();
            map = null;
            marker = null;
            dotNetRef = null;
        }
    }

    function notifyPosition() {
        if (dotNetRef && marker) {
            var ll = marker.getLatLng();
            dotNetRef.invokeMethodAsync('OnPuntoCambiado', ll.lat, ll.lng)
                .catch(function (err) { console.error('[geoMap] Error invocando Blazor:', err); });
        }
    }

    return {
        init: function (elementId, lat, lng, ref) {
            var el = document.getElementById(elementId);
            if (!el) return false;
            if (!hasLeaflet()) return false;

            dispose();
            dotNetRef = ref || null;

            map = L.map(elementId, { attributionControl: false });
            L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
                attribution: '&copy; OpenStreetMap contributors',
                subdomains: 'abc',
                maxZoom: 19
            }).addTo(map);

            if (typeof lat === 'number' && typeof lng === 'number') {
                marker = L.marker([lat, lng], { icon: pinIcon('#1976d2'), draggable: true }).addTo(map);
                marker.on('dragend', notifyPosition);
                map.setView([lat, lng], 16);
            } else {
                map.setView([12.11499, -86.23617], 12);
            }

            map.on('click', function (e) {
                if (marker) marker.setLatLng([e.latlng.lat, e.latlng.lng]);
                else {
                    marker = L.marker([e.latlng.lat, e.latlng.lng], { icon: pinIcon('#1976d2'), draggable: true }).addTo(map);
                    marker.on('dragend', notifyPosition);
                }
                notifyPosition();
            });

            setTimeout(function () { map.invalidateSize(); }, 150);
            return true;
        },

        setPosition: function (lat, lng) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return;
            if (marker) {
                marker.setLatLng([lat, lng]);
            } else {
                marker = L.marker([lat, lng], { icon: pinIcon('#1976d2'), draggable: true }).addTo(map);
                marker.on('dragend', notifyPosition);
            }
            map.setView([lat, lng], Math.max(map.getZoom(), 16));
        },

        getPosition: function () {
            if (!marker) return null;
            var ll = marker.getLatLng();
            return { lat: ll.lat, lng: ll.lng };
        },

        dispose: dispose
    };
})();

window.torreMap = (function () {
    var map = null;
    var layerControl = null;
    var baseLayers = {};
    var markers = {};
    var routeLayer = null;
    var clientLayer = {};
    var clientInfo = {};
    var geofenceCircles = {};
    var geofencesVisible = false;
    var dotNetRef = null;

    function onDragStart(e) {
        var marker = e.target;
        var id = marker._torreClientId;
        var info = clientInfo[id];
        if (info) info.originalLatLng = marker.getLatLng();
    }

    function onDragEnd(e) {
        var marker = e.target;
        var id = marker._torreClientId;
        var ll = marker.getLatLng();
        if (dotNetRef) {
            dotNetRef.invokeMethodAsync('OnClienteArrastrado', id, ll.lat, ll.lng)
                .catch(function (err) { console.error('[torreMap] Error invocando Blazor:', err); });
        }
    }

    document.addEventListener('fullscreenchange', function () {
        if (map) setTimeout(function () { map.invalidateSize(); }, 100);
    });

    function hasLeaflet() {
        return typeof L !== 'undefined' && typeof L.map === 'function';
    }

    function createBaseLayers() {
        var standard = L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap contributors',
            subdomains: 'abc',
            maxZoom: 19
        });
        var satellite = L.layerGroup([
            L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
                maxZoom: 19
            }),
            L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}', {
                maxZoom: 19
            })
        ]);
        return {
            layers: {
                'Estándar': standard,
                'Satélite': satellite
            },
            default: standard
        };
    }

    function pinIcon(color, size) {
        size = size || 34;
        var fill = color || '#1976d2';
        var svg = '<svg xmlns="http://www.w3.org/2000/svg" width="' + size + '" height="' + size + '" viewBox="0 0 24 24" style="filter: drop-shadow(0 1px 2px rgba(0,0,0,.4));">' +
            '<path d="M12 1.5C7.6 1.5 4 5.1 4 9.5c0 5.4 7.4 13 8 13s8-7.6 8-13c0-4.4-3.6-8-8-8z" fill="' + fill + '" stroke="#ffffff" stroke-width="1.4"/>' +
            '<circle cx="12" cy="9.5" r="3" fill="#ffffff"/></svg>';
        return L.divIcon({
            html: svg,
            className: 'torre-map-pin',
            iconSize: [size, size],
            iconAnchor: [size / 2, size],
            popupAnchor: [0, -size + 4]
        });
    }

    function addGeofence(id) {
        var info = clientInfo[id];
        if (!info || !geofencesVisible) return;
        if (typeof info.radio !== 'number' || info.radio <= 0) return;
        if (geofenceCircles[id]) return;
        geofenceCircles[id] = L.circle([info.lat, info.lng], {
            radius: info.radio,
            color: info.color,
            weight: 1,
            fillColor: info.color,
            fillOpacity: 0.12
        }).addTo(map);
    }

    function removeGeofence(id) {
        if (geofenceCircles[id]) {
            map.removeLayer(geofenceCircles[id]);
            delete geofenceCircles[id];
        }
    }

    function bindLabel(layer, label) {
        if (!label) return;
        layer.bindTooltip(label, {
            permanent: true,
            direction: 'top',
            offset: [0, -8],
            opacity: 1,
            className: 'torre-map-label'
        });
    }

    return {
        init: function (elementId) {
            var el = document.getElementById(elementId);
            if (!el) {
                console.warn('[torreMap] Elemento #' + elementId + ' no encontrado en el DOM.');
                return false;
            }
            if (!hasLeaflet()) {
                console.warn('[torreMap] Leaflet (L) no está cargado en esta página. Revisa la referencia al script leaflet.js.');
                return false;
            }
            if (map) {
                if (layerControl) {
                    map.removeControl(layerControl);
                    layerControl = null;
                }
                map.remove();
                map = null;
                markers = {};
                routeLayer = null;
                clientLayer = {};
                clientInfo = {};
                geofenceCircles = {};
                geofencesVisible = false;
            }
            map = L.map(elementId, { attributionControl: false }).setView([12.11499, -86.23617], 12);
            baseLayers = createBaseLayers();
            baseLayers.default.addTo(map);
            layerControl = L.control.layers(baseLayers.layers).addTo(map);
            return true;
        },

        setMarker: function (id, lat, lng, color, title, label) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return false;
            if (markers[id]) {
                markers[id].setLatLng([lat, lng]);
                if (title) markers[id].setPopupContent(title);
            } else {
                markers[id] = L.marker([lat, lng], {
                    icon: pinIcon(color || '#1976d2', 34),
                    riseOnHover: true
                }).addTo(map);
                if (title) markers[id].bindPopup(title);
                bindLabel(markers[id], label);
            }
            return true;
        },

        removeMarker: function (id) {
            if (markers[id]) {
                map.removeLayer(markers[id]);
                delete markers[id];
            }
        },

        clearMarkers: function () {
            Object.keys(markers).forEach(function (id) {
                map.removeLayer(markers[id]);
                delete markers[id];
            });
        },

        drawRoute: function (points) {
            if (!map) return false;
            if (routeLayer) {
                map.removeLayer(routeLayer);
                routeLayer = null;
            }
            var valid = (points || []).filter(function (p) {
                return p && typeof p[0] === 'number' && typeof p[1] === 'number';
            });
            if (valid.length < 2) return false;
            routeLayer = L.polyline(valid, { color: '#1565c0', weight: 3, opacity: 0.7 }).addTo(map);
            return true;
        },

        clearRoute: function () {
            if (routeLayer) {
                map.removeLayer(routeLayer);
                routeLayer = null;
            }
        },

        resetLayers: function () {
            var ids;
            ids = Object.keys(markers);
            for (var i = 0; i < ids.length; i++) {
                map.removeLayer(markers[ids[i]]);
                delete markers[ids[i]];
            }
            ids = Object.keys(clientLayer);
            for (var j = 0; j < ids.length; j++) {
                map.removeLayer(clientLayer[ids[j]]);
                delete clientLayer[ids[j]];
            }
            ids = Object.keys(geofenceCircles);
            for (var k = 0; k < ids.length; k++) {
                map.removeLayer(geofenceCircles[k]);
                delete geofenceCircles[k];
            }
            clientInfo = {};
            if (routeLayer) {
                map.removeLayer(routeLayer);
                routeLayer = null;
            }
        },

        fitToMarkers: function () {
            if (!map) return;
            var all = [];
            Object.keys(markers).forEach(function (id) { all.push(markers[id]); });
            Object.keys(clientLayer).forEach(function (id) { all.push(clientLayer[id]); });
            if (all.length === 0) return;
            var group = L.featureGroup(all);
            map.fitBounds(group.getBounds(), { padding: [30, 30] });
        },

        setClient: function (id, lat, lng, radio, color, title, label) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return false;
            clientInfo[id] = { lat: lat, lng: lng, radio: radio, color: color || '#7b1fa2', title: title || '', originalLatLng: L.latLng(lat, lng) };
            if (clientLayer[id]) {
                clientLayer[id].setLatLng([lat, lng]);
                if (title) clientLayer[id].setPopupContent(title);
                clientInfo[id].originalLatLng = L.latLng(lat, lng);
            } else {
                clientLayer[id] = L.marker([lat, lng], {
                    icon: pinIcon(color || '#7b1fa2', 28),
                    riseOnHover: true,
                    draggable: true
                }).addTo(map);
                clientLayer[id].dragging.disable();
                clientLayer[id]._torreClientId = id;
                if (title) clientLayer[id].bindPopup(title);
                bindLabel(clientLayer[id], label);
            }
            if (geofencesVisible) addGeofence(id);
            return true;
        },

        removeClient: function (id) {
            if (clientLayer[id]) {
                map.removeLayer(clientLayer[id]);
                delete clientLayer[id];
            }
            removeGeofence(id);
            delete clientInfo[id];
        },

        clearClients: function () {
            Object.keys(clientLayer).forEach(function (id) {
                map.removeLayer(clientLayer[id]);
                delete clientLayer[id];
            });
            Object.keys(geofenceCircles).forEach(function (id) {
                map.removeLayer(geofenceCircles[id]);
                delete geofenceCircles[id];
            });
            clientInfo = {};
        },

        toggleFullscreen: function (elementId) {
            var el = document.getElementById(elementId);
            if (!el) return false;
            if (!document.fullscreenElement) {
                el.requestFullscreen().catch(function () { });
            } else if (document.exitFullscreen) {
                document.exitFullscreen();
            }
            return true;
        },

        setClientsDraggable: function (enabled, ref) {
            dotNetRef = ref || dotNetRef;
            Object.keys(clientLayer).forEach(function (id) {
                var marker = clientLayer[id];
                if (!marker) return;
                if (enabled) {
                    marker._torreClientId = id;
                    marker.on('dragstart', onDragStart);
                    marker.on('dragend', onDragEnd);
                    marker.dragging.enable();
                } else {
                    marker.off('dragstart', onDragStart);
                    marker.off('dragend', onDragEnd);
                    marker.dragging.disable();
                }
            });
        },

        resetClientPosition: function (id) {
            var info = clientInfo[id];
            var marker = clientLayer[id];
            if (info && marker && info.originalLatLng) {
                marker.setLatLng(info.originalLatLng);
            }
        },

        setGeofencesVisible: function (show) {
            geofencesVisible = !!show;
            if (geofencesVisible) {
                Object.keys(clientInfo).forEach(addGeofence);
            } else {
                Object.keys(geofenceCircles).forEach(removeGeofence);
            }
        },

        focusClient: function (id) {
            if (!map) return false;
            var info = clientInfo[id];
            if (!info) return false;
            map.setView([info.lat, info.lng], Math.max(map.getZoom(), 15));
            return true;
        },

        focusMarker: function (id) {
            if (!map) return false;
            var m = markers[id];
            if (!m) return false;
            var ll = m.getLatLng();
            map.setView([ll.lat, ll.lng], Math.max(map.getZoom(), 15));
            return true;
        },

        setView: function (lat, lng, zoom) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return;
            map.setView([lat, lng], zoom || 12);
        },

        invalidateSize: function () {
            if (map) map.invalidateSize();
        }
    };
})();

window.gestorMap = (function () {
    var maps = {};

    function hasLeaflet() {
        return typeof L !== 'undefined' && typeof L.map === 'function';
    }

    function estadoColor(estado) {
        switch ((estado || '').toLowerCase()) {
            case 'encurso': return '#ed6c02';
            case 'realizada': return '#2e7d32';
            case 'cancelada': return '#b3261e';
            default: return '#1a237e';
        }
    }

    function pinIcono(numero, color, objetivo) {
        if (objetivo) {
            return L.divIcon({
                className: 'gestor-map-pin gestor-map-pin-objetivo',
                html: '<div class="gestor-map-numero" style="background-color:' + color + ';">' + numero + '</div>',
                iconSize: [34, 34],
                iconAnchor: [17, 17],
                popupAnchor: [0, -18]
            });
        }
        return L.divIcon({
            className: 'gestor-map-pin',
            html: '<div class="gestor-map-numero" style="background-color:' + color + ';">' + numero + '</div>',
            iconSize: [26, 26],
            iconAnchor: [13, 13],
            popupAnchor: [0, -14]
        });
    }

    function userIcon() {
        return L.divIcon({
            className: 'gestor-map-user',
            html: '<div class="gestor-map-user-dot"></div>',
            iconSize: [22, 22],
            iconAnchor: [11, 11]
        });
    }

    function init(elementId, visits, userLat, userLng, dotNetRef, objetivoId) {
        if (!hasLeaflet()) return false;
        if (maps[elementId]) dispose(elementId);

        var el = document.getElementById(elementId);
        if (!el) return false;

        var map = L.map(elementId, { attributionControl: false });
        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '&copy; OpenStreetMap contributors',
            subdomains: 'abc',
            maxZoom: 19
        }).addTo(map);

        var routePoints = [];
        var bounds = L.latLngBounds([]);
        var markers = {};

        visits.forEach(function (v, i) {
            if (typeof v.lat !== 'number' || typeof v.lng !== 'number') return;
            var ll = [v.lat, v.lng];
            routePoints.push(ll);
            bounds.extend(ll);
            var nombre = v.nombre || 'Visita ' + (i + 1);
            var dir = v.direccion || '';
            var esObjetivo = objetivoId && v.id === objetivoId;
            var marker = L.marker(ll, {
                icon: pinIcono(i + 1, estadoColor(v.estado), esObjetivo),
                title: nombre
            }).addTo(map)
              .bindPopup('<strong>' + (i + 1) + '. ' + nombre + '</strong>' + (dir ? '<br/>' + dir : ''));

            marker.visitaId = v.id;
            marker.visitaIndice = i + 1;
            marker._estadoActual = v.estado;
            marker.on('click', function () {
                if (dotNetRef && marker.visitaId) {
                    dotNetRef.invokeMethodAsync('OnMapaVisitaSeleccionada', marker.visitaId)
                        .catch(function () { });
                }
            });
            markers[v.id] = marker;
        });

        if (routePoints.length >= 2) {
            L.polyline(routePoints, { color: '#1a237e', weight: 3, opacity: 0.7, dashArray: '1 6' }).addTo(map);
        }

        if (typeof userLat === 'number' && typeof userLng === 'number') {
            L.marker([userLat, userLng], { icon: userIcon(), title: 'Mi ubicación' }).addTo(map);
            bounds.extend([userLat, userLng]);
        }

        if (bounds.isValid()) {
            map.fitBounds(bounds, { padding: [40, 40] });
        } else {
            map.setView([12.11499, -86.23617], 12);
        }
        setTimeout(function () { map.invalidateSize(); }, 120);

        maps[elementId] = {
            map: map,
            markers: markers,
            dotNetRef: dotNetRef,
            objetivoId: objetivoId || null,
            userLat: userLat,
            userLng: userLng,
            polyObjetivo: null
        };
        trazarRutaObjetivo(maps[elementId]);
        return true;
    }

    function trazarRutaObjetivo(entry) {
        if (!entry || !entry.map) return;
        if (entry.polyObjetivo) {
            entry.map.removeLayer(entry.polyObjetivo);
            entry.polyObjetivo = null;
        }
        if (!entry.objetivoId) return;
        var marker = entry.markers[entry.objetivoId];
        if (!marker) return;
        var dest = marker.getLatLng();
        if (typeof entry.userLat !== 'number' || typeof entry.userLng !== 'number') return;
        entry.polyObjetivo = L.polyline([[entry.userLat, entry.userLng], [dest.lat, dest.lng]], {
            color: '#ed6c02',
            weight: 4,
            opacity: 0.85,
            dashArray: '6 10'
        }).addTo(entry.map);
    }

    function centrar(elementId, lat, lng) {
        var entry = maps[elementId];
        if (!entry || !entry.map) return;
        if (typeof lat === 'number' && typeof lng === 'number') {
            entry.map.setView([lat, lng], 16);
        }
    }

    function marcarObjetivo(elementId, objetivoId, userLat, userLng) {
        var entry = maps[elementId];
        if (!entry || !entry.map) return;
        objetivoId = objetivoId || null;
        if (entry.objetivoId === objetivoId
            && entry.userLat === userLat && entry.userLng === userLng) {
            return;
        }
        entry.objetivoId = objetivoId;
        if (typeof userLat === 'number' && typeof userLng === 'number') {
            entry.userLat = userLat;
            entry.userLng = userLng;
        }

        for (var id in entry.markers) {
            var marker = entry.markers[id];
            if (!marker) continue;
            var esObjetivo = objetivoId && id === objetivoId;
            marker.setIcon(pinIcono(marker.visitaIndice, estadoColor(marker._estadoActual), esObjetivo));
        }
        trazarRutaObjetivo(entry);
    }

    function redimensionar(elementId) {
        var entry = maps[elementId];
        if (!entry || !entry.map) return;
        setTimeout(function () { entry.map.invalidateSize(); }, 80);
    }

    function dispose(elementId) {
        var entry = maps[elementId];
        if (!entry) return;
        if (entry.map) entry.map.remove();
        delete maps[elementId];
    }

    return {
        init: init,
        centrar: centrar,
        marcarObjetivo: marcarObjetivo,
        redimensionar: redimensionar,
        dispose: dispose
    };
})();
