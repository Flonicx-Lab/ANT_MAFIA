// 화면에 보이지 않는 브라우저 입력칸이다. 글자는 게임이 읽어 제 글꼴로 그린다.
mergeInto(LibraryManager.library, {
  $webTextInput: { element: null },

  OpenWebTextInput__deps: ['$webTextInput'],
  OpenWebTextInput: function (text, characterLimit) {
    if (webTextInput.element === null) {
      var element = document.createElement('input');
      element.type = 'text';
      element.autocomplete = 'off';
      element.spellcheck = false;
      element.style.cssText = 'position:fixed;left:50%;top:50%;width:1px;height:1px;padding:0;border:0;opacity:0;pointer-events:none';

      if (characterLimit > 0) {
        element.maxLength = characterLimit;
      }

      element.value = UTF8ToString(text);
      document.body.appendChild(element);
      webTextInput.element = element;
    }

    webTextInput.element.focus();
  },

  ReadWebTextInput__deps: ['$webTextInput'],
  ReadWebTextInput: function () {
    var text = webTextInput.element.value;
    var byteCount = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(byteCount);
    stringToUTF8(text, buffer, byteCount);
    return buffer;
  },

  FindWebTextCaret__deps: ['$webTextInput'],
  FindWebTextCaret: function () {
    return webTextInput.element.selectionEnd;
  },

  CloseWebTextInput__deps: ['$webTextInput'],
  CloseWebTextInput: function () {
    webTextInput.element.remove();
    webTextInput.element = null;
  }
});
