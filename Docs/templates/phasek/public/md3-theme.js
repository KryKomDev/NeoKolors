(function () {
  "use strict";

  function readConfig() {
    var el = document.getElementById("phasek4docfx-config");
    if (!el) return {};
    try {
      return JSON.parse(el.textContent || "{}");
    } catch (_) {
      return {};
    }
  }

  function clamp01(v) {
    return v < 0 ? 0 : v > 1 ? 1 : v;
  }

  function srgbToLinear(c) {
    var v = c / 255;
    return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
  }

  function linearToSrgb(v) {
    var c = clamp01(v);
    var s = c <= 0.0031308 ? 12.92 * c : 1.055 * Math.pow(c, 1 / 2.4) - 0.055;
    return Math.round(clamp01(s) * 255);
  }

  function rgbToOklch(r, g, b) {
    var lr = srgbToLinear(r);
    var lg = srgbToLinear(g);
    var lb = srgbToLinear(b);

    var l = Math.cbrt(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb);
    var m = Math.cbrt(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb);
    var s = Math.cbrt(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb);

    var L = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
    var a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
    var bLab = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;

    var C = Math.sqrt(a * a + bLab * bLab);
    var H = (Math.atan2(bLab, a) * 180) / Math.PI;
    if (H < 0) H += 360;
    return { L: L, C: C, H: H };
  }

  function oklchToLinearRgb(L, C, H) {
    var rad = (H * Math.PI) / 180;
    var a = C * Math.cos(rad);
    var b = C * Math.sin(rad);

    var l_ = L + 0.3963377774 * a + 0.2158037573 * b;
    var m_ = L - 0.1055613458 * a - 0.0638541728 * b;
    var s_ = L - 0.0894841775 * a - 1.2914855480 * b;

    var l = l_ * l_ * l_;
    var m = m_ * m_ * m_;
    var s = s_ * s_ * s_;

    return {
      r: +4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
      g: -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
      b: -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s
    };
  }

  function inGamut(rgb) {
    var eps = -0.0005;
    var max = 1.0005;
    return (
      rgb.r >= eps && rgb.r <= max &&
      rgb.g >= eps && rgb.g <= max &&
      rgb.b >= eps && rgb.b <= max
    );
  }

  function oklchToRgb(L, C, H) {
    if (L <= 0) return { r: 0, g: 0, b: 0 };
    if (L >= 1) return { r: 255, g: 255, b: 255 };

    var test = oklchToLinearRgb(L, C, H);
    if (!inGamut(test)) {
      var low = 0;
      var high = C;
      for (var i = 0; i < 16; i++) {
        var mid = (low + high) * 0.5;
        if (inGamut(oklchToLinearRgb(L, mid, H))) {
          low = mid;
        } else {
          high = mid;
        }
      }
      test = oklchToLinearRgb(L, low, H);
    }

    return {
      r: linearToSrgb(test.r),
      g: linearToSrgb(test.g),
      b: linearToSrgb(test.b)
    };
  }

  function toHex(rgb) {
    function h(n) {
      var s = n.toString(16);
      return s.length === 1 ? "0" + s : s;
    }
    return "#" + h(rgb.r) + h(rgb.g) + h(rgb.b);
  }

  function relativeLuminance(rgb) {
    return (
      0.2126 * srgbToLinear(rgb.r) +
      0.7152 * srgbToLinear(rgb.g) +
      0.0722 * srgbToLinear(rgb.b)
    );
  }

  function contrastRatio(rgb1, rgb2) {
    var l1 = relativeLuminance(rgb1);
    var l2 = relativeLuminance(rgb2);
    var lighter = Math.max(l1, l2);
    var darker = Math.min(l1, l2);
    return (lighter + 0.05) / (darker + 0.05);
  }

  function pickOnColor(bgRgb, darkCandidate, lightCandidate) {
    return contrastRatio(bgRgb, darkCandidate) >= contrastRatio(bgRgb, lightCandidate)
      ? darkCandidate
      : lightCandidate;
  }

  function parseColor(input) {
    if (!input || typeof input !== "string") return null;
    var trimmed = input.trim();
    if (!trimmed) return null;

    var hexMatch = /^#([0-9a-f]{3,4}|[0-9a-f]{6}|[0-9a-f]{8})$/i.exec(trimmed);
    if (hexMatch) {
      var hex = hexMatch[1];
      if (hex.length === 3 || hex.length === 4) {
        return {
          r: parseInt(hex[0] + hex[0], 16),
          g: parseInt(hex[1] + hex[1], 16),
          b: parseInt(hex[2] + hex[2], 16),
          a: hex.length === 4 ? parseInt(hex[3] + hex[3], 16) / 255 : 1
        };
      }
      return {
        r: parseInt(hex.slice(0, 2), 16),
        g: parseInt(hex.slice(2, 4), 16),
        b: parseInt(hex.slice(4, 6), 16),
        a: hex.length === 8 ? parseInt(hex.slice(6, 8), 16) / 255 : 1
      };
    }

    var rgbMatch = /^rgba?\(\s*([^)]+)\s*\)$/i.exec(trimmed);
    if (rgbMatch) {
      var parts = rgbMatch[1].replace(/\//g, " ").replace(/,/g, " ").trim().split(/\s+/);
      if (parts.length >= 3) {
        function parseChan(tok) {
          if (tok.endsWith("%")) {
            return Math.round(clamp01(parseFloat(tok) / 100) * 255);
          }
          return Math.max(0, Math.min(255, Math.round(parseFloat(tok))));
        }
        var r = parseChan(parts[0]);
        var g = parseChan(parts[1]);
        var b = parseChan(parts[2]);
        var a = parts[3] !== undefined ? clamp01(parseFloat(parts[3])) : 1;
        if (!isNaN(r) && !isNaN(g) && !isNaN(b)) {
          return { r: r, g: g, b: b, a: isNaN(a) ? 1 : a };
        }
      }
    }

    try {
      var canvas = document.createElement("canvas");
      canvas.width = 1;
      canvas.height = 1;
      var ctx = canvas.getContext("2d");
      if (ctx) {
        ctx.fillStyle = "#010203";
        ctx.fillStyle = trimmed;
        var norm1 = ctx.fillStyle;
        ctx.fillStyle = "#fefdfc";
        ctx.fillStyle = trimmed;
        var norm2 = ctx.fillStyle;
        if (norm1 === norm2) {
          return parseColor(norm1);
        }
      }
    } catch (_) {}

    return null;
  }

  /**
   * Generates light & dark TUI accent tokens from _accentColor.
   * Dark mode targets the luminous pastel-saturated #cba6f7 bar aesthetic
   * from assets/screenshot.png while light mode targets deep readable contrast.
   */
  function buildAccentPalette(seedRgb) {
    var seed = rgbToOklch(seedRgb.r, seedRgb.g, seedRgb.b);
    var isAchromatic =
      (seedRgb.r === seedRgb.g && seedRgb.g === seedRgb.b) ||
      isNaN(seed.C) ||
      seed.C < 0.015;

    var white = { r: 255, g: 255, b: 255 };
    var black = { r: 0, g: 0, b: 0 };
    var darkInk = { r: 14, g: 14, b: 19 };

    if (isAchromatic) {
      // Strictly neutral monochrome palette (r === g === b, never introduce hue/beige tint)
      var lA = seed.L < 0.15 ? black : { r: 24, g: 24, b: 24 };
      var dA = seed.L > 0.88 ? white : seed.L < 0.15 ? { r: 224, g: 224, b: 224 } : { r: 212, g: 212, b: 212 };
      return {
        light: {
          accent: lA,
          onAccent: white,
          accentHover: { r: 54, g: 54, b: 54 },
          container: { r: 228, g: 228, b: 228 },
          onContainer: black
        },
        dark: {
          accent: dA,
          onAccent: black,
          accentHover: { r: 230, g: 230, b: 230 },
          container: { r: 38, g: 38, b: 38 },
          onContainer: white
        }
      };
    }

    var hue = isNaN(seed.H) ? 286 : seed.H;
    var baseChroma = Math.max(0.05, Math.min(0.22, seed.C));

    // Light mode: deep readable accent bar + subtle solid tint container
    var lAccent = oklchToRgb(0.45, Math.min(0.19, baseChroma * 1.15), hue);
    var lOnAccent = pickOnColor(lAccent, darkInk, white);
    var lAccentHover = oklchToRgb(0.36, Math.min(0.19, baseChroma * 1.15), hue);
    var lContainer = oklchToRgb(0.90, Math.min(0.055, baseChroma * 0.36), hue);
    var lOnContainer = oklchToRgb(0.24, Math.min(0.16, baseChroma * 0.9), hue);

    // Dark mode: luminous desaturated pastel accent (like #cba6f7 on #0c0c10)
    var dAccent = oklchToRgb(0.79, Math.min(0.135, baseChroma * 0.85), hue);
    var dOnAccent = pickOnColor(dAccent, darkInk, white);
    var dAccentHover = oklchToRgb(0.86, Math.min(0.11, baseChroma * 0.72), hue);
    var dContainer = oklchToRgb(0.26, Math.min(0.08, baseChroma * 0.55), hue);
    var dOnContainer = oklchToRgb(0.92, Math.min(0.05, baseChroma * 0.35), hue);

    return {
      light: {
        accent: lAccent,
        onAccent: lOnAccent,
        accentHover: lAccentHover,
        container: lContainer,
        onContainer: lOnContainer
      },
      dark: {
        accent: dAccent,
        onAccent: dOnAccent,
        accentHover: dAccentHover,
        container: dContainer,
        onContainer: dOnContainer
      }
    };
  }

  function cssBlock(selector, pal, isDark) {
    // High-contrast TUI palette
    var bg = isDark ? "#0c0c10" : "#ffffff";
    var surface = isDark ? "#15151d" : "#f1f3f7";
    var tile = isDark ? "#1f202b" : "#e3e6ee";
    var tileHover = isDark ? "#2c2d3b" : "#d2d6e2";
    var selection = isDark ? "#4a4d62" : "#c0c5d4";
    var paneLine = isDark ? "#5d617a" : "#6c7185";
    var mutedLine = isDark ? "#3e4154" : "#a3a8b8";
    var ink = isDark ? "#f5f7ff" : "#000000";
    var inkBody = isDark ? "#edf0fa" : "#0e1016";
    var inkMuted = isDark ? "#a4aac4" : "#4a4f63";
    var blockStrong = isDark ? "#2e3040" : "#14161f";
    var onBlockStrong = isDark ? "#f5f7ff" : "#ffffff";

    var a = pal.accent;
    return (
      selector + " {\n" +
      "  --dfx-accent: " + toHex(a) + ";\n" +
      "  --dfx-accent-rgb: " + a.r + ", " + a.g + ", " + a.b + ";\n" +
      "  --dfx-on-accent: " + toHex(pal.onAccent) + ";\n" +
      "  --dfx-accent-hover: " + toHex(pal.accentHover) + ";\n" +
      "  --dfx-accent-container: " + toHex(pal.container) + ";\n" +
      "  --dfx-on-accent-container: " + toHex(pal.onContainer) + ";\n" +
      "  --dfx-bg: " + bg + ";\n" +
      "  --dfx-surface: " + surface + ";\n" +
      "  --dfx-tile: " + tile + ";\n" +
      "  --dfx-tile-hover: " + tileHover + ";\n" +
      "  --dfx-selection: " + selection + ";\n" +
      "  --dfx-pane-line: " + paneLine + ";\n" +
      "  --dfx-muted-line: " + mutedLine + ";\n" +
      "  --dfx-block-strong: " + blockStrong + ";\n" +
      "  --dfx-on-block-strong: " + onBlockStrong + ";\n" +
      "  --dfx-ink: " + ink + ";\n" +
      "  --dfx-ink-body: " + inkBody + ";\n" +
      "  --dfx-ink-muted: " + inkMuted + ";\n" +
      "  --bs-primary: " + toHex(a) + ";\n" +
      "  --bs-primary-rgb: " + a.r + ", " + a.g + ", " + a.b + ";\n" +
      "  --bs-link-color: " + toHex(a) + ";\n" +
      "  --bs-link-color-rgb: " + a.r + ", " + a.g + ", " + a.b + ";\n" +
      "  --bs-link-hover-color: " + toHex(pal.accentHover) + ";\n" +
      "  --bs-body-bg: " + bg + ";\n" +
      "  --bs-body-color: " + inkBody + ";\n" +
      "  --bs-border-color: " + paneLine + ";\n" +
      "  --bs-tertiary-bg: " + surface + ";\n" +
      "  --bs-secondary-color: " + inkMuted + ";\n" +
      "}\n"
    );
  }

  function applyThemePalette() {
    var config = readConfig();
    var parsed = parseColor(config.accentColor) || { r: 203, g: 166, b: 247, a: 1 };
    var palette = buildAccentPalette(parsed);

    var css =
      cssBlock(':root, [data-bs-theme="light"]', palette.light, false) +
      cssBlock('[data-bs-theme="dark"]', palette.dark, true);

    var styleEl = document.getElementById("phasek4docfx-theme-vars");
    if (!styleEl) {
      styleEl = document.createElement("style");
      styleEl.id = "phasek4docfx-theme-vars";
      document.head.appendChild(styleEl);
    }
    styleEl.textContent = css;

    if (config.reworkedApiLayout) {
      var pathname = (window.location && window.location.pathname) || "";
      var search = (window.location && window.location.search) || "";
      if (/\/api\/(?:index\.html)?$/i.test(pathname) || /[?&]namespaces\b/i.test(search)) {
        document.documentElement.setAttribute("data-phasek4docfx-api-landing", "true");
      }
    }
  }

  window.__phasek4docfxTheme = {
    parseColor: parseColor,
    rgbToOklch: rgbToOklch,
    oklchToRgb: oklchToRgb,
    buildAccentPalette: buildAccentPalette,
    toHex: toHex,
    readConfig: readConfig
  };

  applyThemePalette();
})();
