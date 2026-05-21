# Left Menu Unit Testing Checklist

- Renders configured menu items, nested groups, router links, external links, badges, and disabled states.
- Filters items by permissions, feature flags, viewport rules, and hidden flags.
- Opens the active route branch and highlights the active router item.
- Toggles top-level and nested sections without losing sibling accordion behavior.
- Supports collapsed desktop icon rail and expanded desktop menu states.
- Opens mobile and tablet drawers with a backdrop and closes on item selection, outside click, Escape, and Tab.
- Maintains roving tabindex with ArrowUp, ArrowDown, Home, End, ArrowLeft, ArrowRight, Enter, and Space.
- Exposes accessible roles, aria-expanded, aria-controls, aria-current, aria-disabled, and stable labels.
- Emits event bus messages for configuration, expansion, open state, selection, toggles, and focus changes.
- Keeps tap targets at least 44px high and verifies RTL layout does not overlap labels, icons, or chevrons.
