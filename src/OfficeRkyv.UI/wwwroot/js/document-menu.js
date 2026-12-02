// The keyboard of a document tile's menu (DocumentMenu), and where a menu opened from the keyboard goes.
//
// Radzen's context menu opens where a click was, and it focuses its own list, which the tile's menu does not use. So
// the tile's menu is focused here, and the arrow keys, Home and End move the focus among its entries. Tab and Enter
// work as they do for any button. The key presses are not answered through .NET: the focus moves on the page.

// The point under the focused element, for a menu opened from the keyboard: its left edge and its bottom edge.
export function anchorOfFocus() {
    const element = document.activeElement;
    if (!element || element === document.body) {
        return null;
    }

    const box = element.getBoundingClientRect();
    return { x: box.left, y: box.bottom };
}

// Focuses the first entry once the menu is on screen: the popup is shown after the caller's JavaScript returns.
export function focusFirst(menu) {
    requestAnimationFrame(() => entries(menu)[0]?.focus());
}

export function listenForArrowKeys(menu) {
    menu.addEventListener('keydown', event => {
        const all = entries(menu);
        if (all.length === 0) {
            return;
        }

        const current = all.indexOf(document.activeElement);
        let next;

        switch (event.key) {
            case 'ArrowDown':
                next = current < 0 ? 0 : (current + 1) % all.length;
                break;
            case 'ArrowUp':
                next = current <= 0 ? all.length - 1 : current - 1;
                break;
            case 'Home':
                next = 0;
                break;
            case 'End':
                next = all.length - 1;
                break;
            default:
                return;
        }

        event.preventDefault();
        all[next].focus();
    });
}

// The entries that can take the focus: the buttons with the menu item role that are not disabled.
function entries(menu) {
    return [...menu.querySelectorAll('[role="menuitem"]:not([disabled])')];
}
