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
        var iframe = document.getElementById(iframeId);
        if (!iframe) return;
        var iframeWindow = iframe.contentWindow || iframe.contentDocument;
        if (iframeWindow) {
            iframeWindow.focus();
            iframeWindow.print();
        }
    },

    shareViaWebApi: function (title, text, url) {
        if (!navigator.share) return false;
        navigator.share({ title: title, text: text, url: url }).catch(function () {});
        return true;
    },

    scrollToElement: function (elementId) {
        var el = document.getElementById(elementId);
        if (!el) return;
        el.scrollIntoView({ behavior: 'smooth', block: 'start' });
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

window.torreMap = (function () {
    var map = null;
    var markers = {};
    var routeLayer = null;
    var clientLayer = {};
    var clientInfo = {};
    var geofenceCircles = {};
    var geofencesVisible = false;

    function hasLeaflet() {
        return typeof L !== 'undefined' && typeof L.map === 'function';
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
            offset: [0, -6],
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
                map.remove();
                map = null;
                markers = {};
                routeLayer = null;
                clientLayer = {};
                clientInfo = {};
                geofenceCircles = {};
                geofencesVisible = false;
            }
            map = L.map(elementId).setView([12.11499, -86.23617], 12);
            L.tileLayer('https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png', {
                attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> &copy; <a href="https://carto.com/">CARTO</a>',
                maxZoom: 19
            }).addTo(map);
            return true;
        },

        setMarker: function (id, lat, lng, color, title, label) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return false;
            if (markers[id]) {
                markers[id].setLatLng([lat, lng]);
                if (title) markers[id].setPopupContent(title);
            } else {
                markers[id] = L.circleMarker([lat, lng], {
                    radius: 9,
                    color: '#ffffff',
                    weight: 2,
                    fillColor: color || '#1976d2',
                    fillOpacity: 0.95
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
            var ids = Object.keys(markers);
            if (ids.length === 0) return;
            var group = L.featureGroup(Object.keys(markers).map(function (id) { return markers[id]; }));
            map.fitBounds(group.getBounds(), { padding: [30, 30] });
        },

        setClient: function (id, lat, lng, radio, color, title, label) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return false;
            clientInfo[id] = { lat: lat, lng: lng, radio: radio, color: color || '#7b1fa2', title: title || '' };
            if (clientLayer[id]) {
                clientLayer[id].setLatLng([lat, lng]);
                if (title) clientLayer[id].setPopupContent(title);
            } else {
                clientLayer[id] = L.circleMarker([lat, lng], {
                    radius: 6,
                    color: '#ffffff',
                    weight: 1,
                    fillColor: color || '#7b1fa2',
                    fillOpacity: 0.9
                }).addTo(map);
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
        }
    };
})();
