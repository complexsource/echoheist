mergeInto(LibraryManager.library, {
  EchoReport: function (p,l,s,c,x,y,f,h) {
    var state=window.echoPlayer.status;
    state.page=p;state.level=l;state.score=s;state.count=c;state.x=x;state.y=y;state.flags=f;state.lives=h;
  },
  EchoFeedback: function (effect,sound,vibrate) { window.echoPlayer.feedback(effect,sound,vibrate); }
});
