mergeInto(LibraryManager.library, {
  AB_StorageGet__deps: ['$UTF8ToString', '$stringToNewUTF8'],
  AB_StorageGet: function (keyPtr) {
    try {
      var key = UTF8ToString(keyPtr);
      var val = window.localStorage.getItem(key);
      if (val === null || val === undefined) {
        return 0;
      }
      return stringToNewUTF8(val);
    } catch (e) {
      return 0;
    }
  },

  AB_StorageSet__deps: ['$UTF8ToString'],
  AB_StorageSet: function (keyPtr, valuePtr) {
    try {
      var key = UTF8ToString(keyPtr);
      var val = UTF8ToString(valuePtr);
      window.localStorage.setItem(key, val);
    } catch (e) {}
  },

  AB_StorageRemove__deps: ['$UTF8ToString'],
  AB_StorageRemove: function (keyPtr) {
    try {
      var key = UTF8ToString(keyPtr);
      window.localStorage.removeItem(key);
    } catch (e) {}
  },

  AB_StorageHasKey__deps: ['$UTF8ToString'],
  AB_StorageHasKey: function (keyPtr) {
    try {
      var key = UTF8ToString(keyPtr);
      return window.localStorage.getItem(key) !== null ? 1 : 0;
    } catch (e) {
      return 0;
    }
  }
});
