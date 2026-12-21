mergeInto(LibraryManager.library, {
  RushCanPlay: function () {
    return window['rushRoom'] && window['rushRoom']['playing']() ? 1 : 0;
  },
  RushEvent: function (kind, points) {
    if (window['rushRoom']) window['rushRoom']['event'](kind, points);
  }
});
