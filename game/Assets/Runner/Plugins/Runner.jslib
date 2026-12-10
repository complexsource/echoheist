mergeInto(LibraryManager.library, {
  EchoInset: function (edge) {
    return window.echoInsets ? window.echoInsets[edge] : 0;
  },
  EchoReport: function (p,l,s,c,x,y,f,h) {
    var state=window.echoPlayer.status;
    state.page=p;state.level=l;state.score=s;state.count=c;state.x=x;state.y=y;state.flags=f;state.lives=h;
  },
  EchoLocal: function (op,data) {
    if ((location.hostname !== '127.0.0.1' && location.hostname !== 'localhost') || !window.echoHub) return 0;
    if (op) window.echoHub(op,UTF8ToString(data));
    return 1;
  },
  EchoFeedback: function (effect,sound,vibrate) { window.echoPlayer.feedback(effect,sound,vibrate); }
});
