mergeInto(LibraryManager.library, {
  RunnerRead: function () { return window.shadowRunner.read(); },
  RunnerHud: function (level,score,count,state,dash,echo,hits,elapsed,chain,stars) {
    window.shadowRunner.hud(level,score,count,state,dash,echo,hits,elapsed,chain,stars);
  },
  RunnerFx: function (id) { window.shadowRunner.fx(id); }
});
