const VALID_DIMENSION_RE = /^(?:auto|\d+(?:\.\d+)?(?:px|%|em|rem|vw|vh|ch|vmin|vmax)?)$/i;
const VALID_ALIGN_RE = /^(?:left|center|right)$/i;

function isInsideCode(node) {
  let cur = node.parentElement;
  while (cur) {
    const tag = cur.tagName;
    if (tag === "PRE" || tag === "CODE" || tag === "SCRIPT" || tag === "STYLE" || tag === "TEXTAREA") {
      return true;
    }
    cur = cur.parentElement;
  }
  return false;
}

export function parseImageAttributes(attrText) {
  if (!attrText || typeof attrText !== "string") return null;
  const attrs = {};

  const pairRe = /\b(width|height|align)\s*=\s*(?:"([^"]+)"|'([^']+)'|([^\s}]+))/gi;
  let match;
  while ((match = pairRe.exec(attrText)) !== null) {
    const key = match[1].toLowerCase();
    const rawVal = (match[2] || match[3] || match[4] || "").trim();
    if (key === "align") {
      if (VALID_ALIGN_RE.test(rawVal)) {
        attrs.align = rawVal.toLowerCase();
      }
    } else if (VALID_DIMENSION_RE.test(rawVal)) {
      attrs[key] = /^\d+(?:\.\d+)?$/.test(rawVal) ? `${rawVal}px` : rawVal;
    }
  }

  // Also allow shorthand {left}, {center}, {right} or {.left}, {.center}, {.right}
  if (!attrs.align) {
    const stripped = attrText.replace(pairRe, " ");
    const shorthandMatch = /(?:^|\s)\.?((?:left|center|right))(?=\s|$)/i.exec(stripped);
    if (shorthandMatch) {
      attrs.align = shorthandMatch[1].toLowerCase();
    }
  }

  return Object.keys(attrs).length > 0 ? attrs : null;
}

export function parseSizeAttributes(attrText) {
  return parseImageAttributes(attrText);
}

export function applyDimensions(img, dims) {
  if (!dims) return;
  if (dims.width) {
    img.style.width = dims.width;
    img.style.maxWidth = "100%";
  }
  if (dims.height) {
    img.style.height = dims.height;
    if (!dims.width) {
      img.style.width = "auto";
    }
  } else if (dims.width) {
    img.style.height = "auto";
  }
}

export function applyImageAttributes(img, attrs) {
  if (!attrs) return;
  applyDimensions(img, attrs);
  if (attrs.align) {
    img.classList.add(`phasek4docfx-align-${attrs.align}`);
  }
}

function createResponsiveImg(src, alt, themeClass, attrs) {
  const img = document.createElement("img");
  img.src = src;
  img.alt = alt;
  img.className = `${themeClass} img-fluid`;
  applyImageAttributes(img, attrs);
  return img;
}

/**
 * Transforms:
 * 1. ?[alt](light-url)(dark-url) and ?[alt](light-url)(dark-url){width=... height=... align=...}
 * 2. ![alt](url){width=... height=... align=...} (also supports shorthand {left|center|right})
 */
export function applyResponsiveImages(root) {
  if (!root) return;

  // Pass 1: Responsive images ?[alt](light)(dark){...}
  const anchors = Array.from(root.querySelectorAll("a[href]"));
  for (const anchor of anchors) {
    if (isInsideCode(anchor)) continue;
    const prev = anchor.previousSibling;
    const next = anchor.nextSibling;
    if (!prev || prev.nodeType !== Node.TEXT_NODE) continue;
    if (!next || next.nodeType !== Node.TEXT_NODE) continue;
    if (!prev.nodeValue.endsWith("?")) continue;

    const nextMatch = /^\(([^)]+)\)(?:\s*\{([^}]+)\})?/.exec(next.nodeValue);
    if (!nextMatch) continue;

    const lightUrl = anchor.getAttribute("href");
    const darkUrl = nextMatch[1].trim();
    if (!lightUrl || !darkUrl) continue;

    const attrs = nextMatch[2] ? parseImageAttributes(nextMatch[2]) : null;
    const alt = anchor.textContent || "";

    // Trim trailing '?' from previous text node
    prev.nodeValue = prev.nodeValue.slice(0, -1);
    // Trim '(darkUrl){...}' from next text node
    next.nodeValue = next.nodeValue.slice(nextMatch[0].length);

    const lightImg = createResponsiveImg(lightUrl, alt, "light-theme-only", attrs);
    const darkImg = createResponsiveImg(darkUrl, alt, "dark-theme-only", attrs);

    const parent = anchor.parentNode;
    parent.insertBefore(lightImg, anchor);
    parent.insertBefore(darkImg, anchor);
    parent.removeChild(anchor);
  }

  // Pass 2: Standard images followed by {width=... height=... align=...}
  const images = Array.from(root.querySelectorAll("img"));
  for (const img of images) {
    if (isInsideCode(img)) continue;
    const next = img.nextSibling;
    if (!next || next.nodeType !== Node.TEXT_NODE) continue;

    const attrMatch = /^\s*\{([^}]+)\}/.exec(next.nodeValue);
    if (!attrMatch) continue;

    const attrs = parseImageAttributes(attrMatch[1]);
    if (!attrs) continue;

    applyImageAttributes(img, attrs);
    next.nodeValue = next.nodeValue.slice(attrMatch[0].length);
  }
}
