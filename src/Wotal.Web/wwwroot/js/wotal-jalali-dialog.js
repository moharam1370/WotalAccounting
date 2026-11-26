// Calendar popup in the browser's native top layer.
// It must not inherit sizing or clipping from a parent MudBlazor dialog.
window.wotalJalaliDialog = {
    open(dialog) {
        if (!(dialog instanceof HTMLDialogElement)) return;
        if (!dialog.dataset.wotalOutsideClick) {
            dialog.addEventListener('click', (event) => {
                if (event.target !== dialog) return;
                const bounds = dialog.getBoundingClientRect();
                const outside = event.clientX < bounds.left || event.clientX > bounds.right ||
                                event.clientY < bounds.top || event.clientY > bounds.bottom;
                if (outside && dialog.open) dialog.close();
            });
            dialog.dataset.wotalOutsideClick = '1';
        }
        if (!dialog.open) dialog.showModal();
    },
    close(dialog) {
        if (dialog instanceof HTMLDialogElement && dialog.open) dialog.close();
    }
};
