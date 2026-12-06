const PREDEFINED_CALLOUTS = [
  { className: "NOTE", key: "NOTE", icon: "info" },
  { className: "TIP", key: "TIP", icon: "lightbulb" },
  { className: "IMPORTANT", key: "IMPORTANT", icon: "priority_high" },
  { className: "WARNING", key: "WARNING", icon: "warning" },
  { className: "CAUTION", key: "CAUTION", icon: "report" }
];

function buildMaterialSymbol(iconName) {
  const span = document.createElement("span");
  span.className = "material-symbols-sharp phasek4docfx-callout-icon";
  span.setAttribute("aria-hidden", "true");
  span.textContent = iconName;
  return span;
}

function setCalloutHeading(box, headingText, iconName) {
  let heading = box.querySelector(":scope > h5");
  if (!heading) {
    heading = document.createElement("h5");
    heading.className = "alert-heading";
    box.insertBefore(heading, box.firstChild);
  }

  if (heading.dataset.phasek4docfxEnhanced === "true") {
    return;
  }

  const label = headingText !== null && headingText !== undefined
    ? headingText
    : heading.textContent.trim();

  heading.textContent = "";
  if (iconName) {
    heading.appendChild(buildMaterialSymbol(iconName));
  }
  const textSpan = document.createElement("span");
  textSpan.textContent = label;
  heading.appendChild(textSpan);
  heading.dataset.phasek4docfxEnhanced = "true";
}

function applyCustomCalloutColors(box, colorInput) {
  const themeApi = window.__phasek4docfxTheme;
  if (!themeApi) return;

  const parsed = themeApi.parseColor(colorInput);
  if (!parsed) return;

  const isDark = document.documentElement.getAttribute("data-bs-theme") === "dark";
  const oklch = themeApi.rgbToOklch(parsed.r, parsed.g, parsed.b);
  const hue = isNaN(oklch.H) ? 305 : oklch.H;
  const chroma = Math.max(0.05, Math.min(0.22, oklch.C || 0.14));

  const accent = isDark
    ? themeApi.toHex(themeApi.oklchToRgb(0.78, Math.min(0.13, chroma * 0.72), hue))
    : themeApi.toHex(parsed);
  const fg = isDark
    ? themeApi.toHex(themeApi.oklchToRgb(0.84, Math.min(0.12, chroma * 0.72), hue))
    : themeApi.toHex(themeApi.oklchToRgb(0.42, Math.min(0.18, chroma), hue));
  const bg = isDark
    ? themeApi.toHex(themeApi.oklchToRgb(0.20, Math.min(0.06, chroma * 0.35), hue))
    : themeApi.toHex(themeApi.oklchToRgb(0.94, Math.min(0.04, chroma * 0.25), hue));
  const border = isDark
    ? themeApi.toHex(themeApi.oklchToRgb(0.36, Math.min(0.08, chroma * 0.5), hue))
    : themeApi.toHex(themeApi.oklchToRgb(0.75, Math.min(0.08, chroma * 0.5), hue));

  box.style.setProperty("--phasek4docfx-callout-color", accent);
  box.style.setProperty("--phasek4docfx-callout-fg", fg);
  box.style.setProperty("--phasek4docfx-callout-bg", bg);
  box.style.setProperty("--phasek4docfx-callout-border", border);
}

export function applyCallouts(root, config) {
  if (!root || !config) return;
  const headings = config.calloutHeadings || {};

  // 1. Predefined callouts (NOTE, TIP, IMPORTANT, WARNING, CAUTION)
  for (const def of PREDEFINED_CALLOUTS) {
    const boxes = root.querySelectorAll(`.${def.className}`);
    for (const box of boxes) {
      box.classList.add("alert", "phasek4docfx-callout-enhanced");
      const overrideHeading = headings[def.key] || null;
      setCalloutHeading(box, overrideHeading, def.icon);
    }
  }

  // 2. Custom callouts from globalMetadata._customCallouts
  const customCallouts = Array.isArray(config.customCallouts) ? config.customCallouts : [];
  if (customCallouts.length === 0) return;

  const styledBoxes = [];
  for (const item of customCallouts) {
    if (!item || !item.name) continue;
    const selector = `.${CSS.escape(item.name)}`;
    const boxes = root.querySelectorAll(selector);
    for (const box of boxes) {
      box.classList.add("alert", "phasek4docfx-callout-enhanced", "phasek4docfx-callout-custom");
      setCalloutHeading(box, item.heading || item.name, item.icon || "info");
      applyCustomCalloutColors(box, item.color || "#610f7f");
      styledBoxes.push({ box, color: item.color || "#610f7f" });
    }
  }

  if (styledBoxes.length > 0) {
    const observer = new MutationObserver(() => {
      for (const entry of styledBoxes) {
        applyCustomCalloutColors(entry.box, entry.color);
      }
    });
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ["data-bs-theme"]
    });
  }
}
