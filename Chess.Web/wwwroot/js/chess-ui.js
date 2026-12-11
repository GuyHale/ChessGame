window.chessUi = {
    // Keeps the highlighted move visible as the game plays, without moving the page itself.
    scrollCurrentMoveIntoView() {
        const current = document.querySelector(".move.current");
        const list = current?.closest(".move-list");
        if (!current || !list) return;

        const itemTop = current.offsetTop; // .move-list is position: relative
        const itemBottom = itemTop + current.offsetHeight;
        if (itemTop < list.scrollTop) {
            list.scrollTop = itemTop - 8;
        } else if (itemBottom > list.scrollTop + list.clientHeight) {
            list.scrollTop = itemBottom - list.clientHeight + 8;
        }
    }
};
