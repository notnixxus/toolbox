// Minimaler Service Worker: App-Hülle cachen (offline öffnen), API immer live.
var C = "toolbox-dash-v1";
var SHELL = ["./", "manifest.webmanifest", "app/icon-192.png", "app/icon-512.png", "app/icon-180.png"];
self.addEventListener("install", function (e) {
  self.skipWaiting();
  e.waitUntil(caches.open(C).then(function (c) { return c.addAll(SHELL).catch(function () {}); }));
});
self.addEventListener("activate", function (e) {
  e.waitUntil(caches.keys().then(function (ks) {
    return Promise.all(ks.map(function (k) { return k === C ? null : caches.delete(k); }));
  }).then(function () { return self.clients.claim(); }));
});
self.addEventListener("fetch", function (e) {
  if (e.request.method !== "GET") return;
  var u = new URL(e.request.url);
  // Supabase/GitHub nie cachen -> immer frische Daten
  if (u.hostname.indexOf("supabase") >= 0 || u.hostname.indexOf("github") >= 0) return;
  e.respondWith(
    fetch(e.request).then(function (r) {
      var cp = r.clone(); caches.open(C).then(function (c) { c.put(e.request, cp); }); return r;
    }).catch(function () { return caches.match(e.request); })
  );
});
