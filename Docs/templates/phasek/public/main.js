import { applyResponsiveImages } from "./responsive-images.js";
import { applyCallouts } from "./callouts.js";
import { applyReworkedApiLayout } from "./api-layout.js";

function readConfig() {
  if (window.__phasek4docfxTheme && typeof window.__phasek4docfxTheme.readConfig === "function") {
    return window.__phasek4docfxTheme.readConfig();
  }
  const el = document.getElementById("phasek4docfx-config");
  if (!el) return {};
  try {
    return JSON.parse(el.textContent || "{}");
  } catch (_) {
    return {};
  }
}

export default {
  start() {
    const config = readConfig();
    const article = document.querySelector("article");
    applyResponsiveImages(article);
    applyCallouts(article, config);
    applyReworkedApiLayout(config);
  }
};
