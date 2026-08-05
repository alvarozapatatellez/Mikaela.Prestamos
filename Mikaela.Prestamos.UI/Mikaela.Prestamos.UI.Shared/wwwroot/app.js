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

    function hasLeaflet() {
        return typeof L !== 'undefined' && typeof L.map === 'function';
    }

    return {
        init: function (elementId) {
            if (!hasLeaflet()) return false;
            var el = document.getElementById(elementId);
            if (!el) return false;
            if (map) {
                map.remove();
                map = null;
                markers = {};
                routeLayer = null;
            }
            map = L.map(elementId).setView([12.11499, -86.23617], 12);
            L.tileLayer('https://{s}.basemaps.cartocdn.com/light_all/{z}/{x}/{y}{r}.png', {
                attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> &copy; <a href="https://carto.com/">CARTO</a>',
                maxZoom: 19
            }).addTo(map);
            return true;
        },

        setMarker: function (id, lat, lng, color, title) {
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

        fitToMarkers: function () {
            if (!map) return;
            var ids = Object.keys(markers);
            if (ids.length === 0) return;
            var group = L.featureGroup(Object.keys(markers).map(function (id) { return markers[id]; }));
            map.fitBounds(group.getBounds(), { padding: [30, 30] });
        },

        setView: function (lat, lng, zoom) {
            if (!map || typeof lat !== 'number' || typeof lng !== 'number') return;
            map.setView([lat, lng], zoom || 12);
        }
    };
})();
