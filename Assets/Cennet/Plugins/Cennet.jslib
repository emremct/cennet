mergeInto(LibraryManager.library, {
  CennetPhone: function () { return /iPhone|iPad|iPod|Android/i.test(navigator.userAgent) || (navigator.maxTouchPoints > 1 && /Macintosh/.test(navigator.userAgent)) ? 1 : 0; },
  CennetIsFull: function () { return (document.fullscreenElement || document.webkitFullscreenElement) ? 1 : 0; },
  CennetCanFull: function () { var e = document.documentElement; return (e.requestFullscreen || e.webkitRequestFullscreen) && document.fullscreenEnabled !== false ? 1 : 0; },
  CennetFull: function () {
    if (document.fullscreenElement || document.webkitFullscreenElement) { (document.exitFullscreen || document.webkitExitFullscreen).call(document); return; }
    var e = document.documentElement, ask = function () { var f = e.requestFullscreen || e.webkitRequestFullscreen, p = f ? f.call(e) : null; if (p && p.then && screen.orientation && screen.orientation.lock) p.then(function () { screen.orientation.lock("landscape").catch(function () {}); }, function () {}); return p; };
    // browsers only allow this right after a click or a key; if this moment has passed, the release of the same click will do
    var later = function () { var go = function () { window.removeEventListener("pointerup", go, true); window.removeEventListener("keyup", go, true); if (!document.fullscreenElement) { var q = ask(); if (q && q.catch) q.catch(function () {}); } }; window.addEventListener("pointerup", go, true); window.addEventListener("keyup", go, true); };
    var p = ask(); if (p && p.catch) p.catch(later);
  }
});
