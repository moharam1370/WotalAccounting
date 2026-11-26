(() => {
    function field(event) {
        const input = event.target;
        return input instanceof HTMLInputElement && input.closest(".wt-grouped-number") ? input : null;
    }

    function normalize(text) {
        return text.replace(/[۰-۹٠-٩]/g, ch => String(ch.charCodeAt(0) & 15))
                   .replace(/[,٬]/g, "").replace(/٫/g, ".");
    }

    function group(event) {
        const input = field(event);
        if (!input || event.isComposing) return;
        const raw = normalize(input.value);
        if (!/^-?\d*(?:\.\d*)?$/.test(raw)) return;
        const [whole, fraction] = raw.split(".");
        const formatted = whole.replace(/\B(?=(\d{3})+(?!\d))/g, ",")
            + (fraction === undefined ? "" : "." + fraction);
        if (input.value === formatted) return;
        const offset = normalize(input.value.slice(0, input.selectionStart)).length;
        input.value = formatted;
        let pos = 0, count = 0;
        while (pos < formatted.length && count < offset) {
            if (formatted[pos++] !== ",") count++;
        }
        input.setSelectionRange(pos, pos);
    }

    // Move past grouping marks so Backspace and Delete remove a digit.
    document.addEventListener("beforeinput", event => {
        const input = field(event);
        if (!input || input.selectionStart !== input.selectionEnd) return;
        const pos = input.selectionStart;
        if (event.inputType === "deleteContentBackward" && input.value[pos - 1] === ",")
            input.setSelectionRange(pos - 1, pos - 1);
        if (event.inputType === "deleteContentForward" && input.value[pos] === ",")
            input.setSelectionRange(pos + 1, pos + 1);
    }, true);
    document.addEventListener("input", group, true);
    document.addEventListener("focusout", group, true);
})();
