const MEMBER_ORDER = [
  { key: "Class", label: "Class", plural: "Classes", badge: "C", chipClass: "phasek4docfx-chip-class" },
  { key: "Struct", label: "Struct", plural: "Structs", badge: "S", chipClass: "phasek4docfx-chip-struct" },
  { key: "Interface", label: "Interface", plural: "Interfaces", badge: "I", chipClass: "phasek4docfx-chip-interface" },
  { key: "Enum", label: "Enum", plural: "Enums", badge: "E", chipClass: "phasek4docfx-chip-enum" },
  { key: "Delegate", label: "Delegate", plural: "Delegates", badge: "D", chipClass: "phasek4docfx-chip-delegate" }
];

const MEMBER_MAP = new Map(MEMBER_ORDER.map((m) => [m.key.toLowerCase(), m]));

function getMeta(name) {
  const el = document.querySelector(`meta[name="${name}"]`);
  return el ? el.getAttribute("content") : null;
}

function normalizePath(urlStr) {
  try {
    const u = new URL(urlStr, window.location.href);
    return u.pathname.replace(/\/index\.html$/i, "/").toLowerCase();
  } catch (_) {
    return String(urlStr || "").toLowerCase();
  }
}

function isApiToc(items, tocUrl) {
  if (!Array.isArray(items) || items.length === 0) return false;
  if (/\/api\/toc\.json$/i.test(tocUrl.pathname)) return true;
  return items.some((it) => it && typeof it.type === "string" && it.type.toLowerCase() === "namespace");
}

function collectNamespaces(items, tocBaseUrl, out = []) {
  if (!Array.isArray(items)) return out;
  for (const item of items) {
    if (!item) continue;
    const typeLower = (item.type || "").toLowerCase();
    const hasTypedChildren = Array.isArray(item.items) && item.items.some((c) => {
      const ct = (c && c.type ? c.type : "").toLowerCase();
      return MEMBER_MAP.has(ct);
    });

    if (typeLower === "namespace" || hasTypedChildren) {
      const resolvedHref = item.href ? new URL(item.href, tocBaseUrl).href : null;
      const directTypes = (item.items || []).filter((c) => {
        const ct = (c && c.type ? c.type : "").toLowerCase();
        return ct !== "namespace";
      });
      out.push({
        uid: item.uid || item.name,
        name: item.name || item.uid,
        href: resolvedHref,
        items: directTypes.map((c) => ({
          uid: c.uid || c.name,
          name: c.name || c.uid,
          type: c.type || "",
          href: c.href ? new URL(c.href, tocBaseUrl).href : null
        }))
      });
    }

    if (Array.isArray(item.items) && item.items.length > 0) {
      const subNamespaces = item.items.filter((c) => (c && c.type ? c.type : "").toLowerCase() === "namespace");
      if (subNamespaces.length > 0) {
        collectNamespaces(subNamespaces, tocBaseUrl, out);
      }
    }
  }
  return out;
}

function countMemberTypes(items) {
  const counts = new Map();
  for (const child of items) {
    const typeKey = (child.type || "Class").toLowerCase();
    counts.set(typeKey, (counts.get(typeKey) || 0) + 1);
  }
  return counts;
}

function createMemberChips(items) {
  const counts = countMemberTypes(items);
  const container = document.createElement("div");
  container.className = "phasek4docfx-chips";

  for (const def of MEMBER_ORDER) {
    const count = counts.get(def.key.toLowerCase()) || 0;
    if (count === 0) continue;
    const chip = document.createElement("span");
    chip.className = `phasek4docfx-chip ${def.chipClass}`;
    chip.textContent = `${count} ${count === 1 ? def.label : def.plural}`;
    container.appendChild(chip);
  }

  if (container.childElementCount === 0) {
    const empty = document.createElement("span");
    empty.className = "text-secondary small";
    empty.textContent = "—";
    container.appendChild(empty);
  }

  return container;
}

async function fetchNamespaceSummary(nsHref) {
  if (!nsHref) return null;
  try {
    const res = await fetch(nsHref);
    if (!res.ok) return null;
    const html = await res.text();
    const doc = new DOMParser().parseFromString(html, "text/html");
    const summaryEl = doc.querySelector("article .markdown.level0.summary, article .markdown.summary");
    if (!summaryEl) return null;
    const trimmed = summaryEl.innerHTML.trim();
    if (!trimmed) return null;

    // Rewrite relative links inside the fetched summary against the namespace page URL
    const wrapper = document.createElement("div");
    wrapper.innerHTML = trimmed;
    for (const a of wrapper.querySelectorAll("a[href]")) {
      const rawHref = a.getAttribute("href");
      if (rawHref && !rawHref.startsWith("#") && !/^[a-z]+:/i.test(rawHref)) {
        a.setAttribute("href", new URL(rawHref, nsHref).href);
      }
    }
    return wrapper.innerHTML;
  } catch (_) {
    return null;
  }
}

async function runPool(tasks, concurrency) {
  let index = 0;
  async function worker() {
    while (index < tasks.length) {
      const cur = index++;
      await tasks[cur]();
    }
  }
  const workers = Array.from({ length: Math.min(concurrency, tasks.length) }, worker);
  await Promise.all(workers);
}

async function renderNamespacesLanding(namespaces) {
  const article = document.querySelector("article");
  if (!article) return;

  article.innerHTML = "";

  const header = document.createElement("div");
  header.className = "phasek4docfx-ns-explorer-header";

  const titleWrap = document.createElement("div");
  const h1 = document.createElement("h1");
  h1.textContent = "API Namespaces";
  const sub = document.createElement("p");
  sub.className = "phasek4docfx-ns-explorer-sub";
  sub.textContent = `${namespaces.length} namespace${namespaces.length === 1 ? "" : "s"} available`;
  titleWrap.appendChild(h1);
  titleWrap.appendChild(sub);

  const filterWrap = document.createElement("div");
  filterWrap.className = "phasek4docfx-ns-filter-wrap";
  const filterInput = document.createElement("input");
  filterInput.type = "search";
  filterInput.className = "form-control";
  filterInput.placeholder = "Filter namespaces...";
  filterInput.setAttribute("aria-label", "Filter namespaces");
  filterWrap.appendChild(filterInput);

  header.appendChild(titleWrap);
  header.appendChild(filterWrap);
  article.appendChild(header);

  const tableWrap = document.createElement("div");
  tableWrap.className = "phasek4docfx-ns-table-wrap";

  const table = document.createElement("table");
  table.className = "phasek4docfx-ns-table";

  const thead = document.createElement("thead");
  const headRow = document.createElement("tr");
  for (const colTitle of ["Namespace", "Members", "Description"]) {
    const th = document.createElement("th");
    th.textContent = colTitle;
    headRow.appendChild(th);
  }
  thead.appendChild(headRow);
  table.appendChild(thead);

  const tbody = document.createElement("tbody");
  const rows = [];
  const summaryTasks = [];

  for (const ns of namespaces) {
    const tr = document.createElement("tr");

    // 1. Namespace link
    const tdName = document.createElement("td");
    if (ns.href) {
      const link = document.createElement("a");
      link.className = "phasek4docfx-ns-link";
      link.href = ns.href;
      link.textContent = ns.name;
      tdName.appendChild(link);
    } else {
      const span = document.createElement("span");
      span.className = "phasek4docfx-ns-link";
      span.textContent = ns.name;
      tdName.appendChild(span);
    }

    // 2. Child member metric chips
    const tdMembers = document.createElement("td");
    tdMembers.appendChild(createMemberChips(ns.items));

    // 3. Description (asynchronously fetched)
    const tdDesc = document.createElement("td");
    tdDesc.className = "phasek4docfx-ns-desc";
    const loader = document.createElement("span");
    loader.className = "phasek4docfx-ns-desc-loading";
    loader.setAttribute("aria-label", "Loading namespace summary");
    tdDesc.appendChild(loader);

    tr.appendChild(tdName);
    tr.appendChild(tdMembers);
    tr.appendChild(tdDesc);
    tbody.appendChild(tr);

    rows.push({ tr, name: ns.name.toLowerCase(), tdDesc });
    summaryTasks.push(async () => {
      const summaryHtml = await fetchNamespaceSummary(ns.href);
      if (summaryHtml) {
        tdDesc.innerHTML = summaryHtml;
      } else {
        tdDesc.innerHTML = '<span class="text-secondary">—</span>';
      }
    });
  }

  table.appendChild(tbody);
  tableWrap.appendChild(table);
  article.appendChild(tableWrap);

  filterInput.addEventListener("input", () => {
    const q = filterInput.value.trim().toLowerCase();
    for (const row of rows) {
      row.tr.style.display = !q || row.name.includes(q) || row.tdDesc.textContent.toLowerCase().includes(q)
        ? ""
        : "none";
    }
  });

  // Fetch namespace descriptions asynchronously without blocking page render
  runPool(summaryTasks, 6);
}

function findActiveNamespace(namespaces) {
  const metaNs = getMeta("phasek4docfx:namespace");
  if (metaNs) {
    const byUid = namespaces.find((ns) => ns.uid === metaNs || ns.name === metaNs);
    if (byUid) return byUid;
  }

  const currentPath = normalizePath(window.location.href);
  for (const ns of namespaces) {
    if (ns.href && normalizePath(ns.href) === currentPath) {
      return ns;
    }
    if (ns.items.some((child) => child.href && normalizePath(child.href) === currentPath)) {
      return ns;
    }
  }
  return null;
}

function renderFlattenedToc(activeNs) {
  const tocEl = document.getElementById("toc");
  if (!tocEl || !activeNs) return;

  const currentPath = normalizePath(window.location.href);
  const isNsPage = activeNs.href && normalizePath(activeNs.href) === currentPath;

  const wrapper = document.createElement("div");
  wrapper.className = "phasek4docfx-flat-toc";

  const header = document.createElement("div");
  header.className = "phasek4docfx-flat-toc-header";
  header.textContent = activeNs.name;
  wrapper.appendChild(header);

  // Filter input scoped to the active namespace
  const filterForm = document.createElement("form");
  filterForm.className = "filter mb-2";
  filterForm.addEventListener("submit", (e) => e.preventDefault());
  const filterIcon = document.createElement("i");
  filterIcon.className = "bi bi-filter";
  const filterInput = document.createElement("input");
  filterInput.type = "search";
  filterInput.className = "form-control";
  filterInput.placeholder = getMeta("loc:tocFilter") || "Filter by title";
  filterInput.autocomplete = "off";
  filterForm.appendChild(filterIcon);
  filterForm.appendChild(filterInput);
  wrapper.appendChild(filterForm);

  const list = document.createElement("ul");
  list.className = "phasek4docfx-flat-toc-list";

  // Prepend Overview item for the namespace itself
  const overviewLi = document.createElement("li");
  overviewLi.className = `phasek4docfx-flat-toc-item is-overview${isNsPage ? " is-active" : ""}`;
  const overviewA = document.createElement("a");
  overviewA.href = activeNs.href || "#";
  const overviewName = document.createElement("span");
  overviewName.className = "phasek4docfx-flat-toc-name";
  overviewName.textContent = "Overview";
  overviewA.appendChild(overviewName);
  overviewLi.appendChild(overviewA);
  list.appendChild(overviewLi);

  const childRows = [];
  for (const child of activeNs.items) {
    const isChildActive = child.href && normalizePath(child.href) === currentPath;
    const li = document.createElement("li");
    li.className = `phasek4docfx-flat-toc-item${isChildActive ? " is-active" : ""}`;

    const a = document.createElement("a");
    a.href = child.href || "#";

    const nameSpan = document.createElement("span");
    nameSpan.className = "phasek4docfx-flat-toc-name";
    nameSpan.textContent = child.name;
    a.appendChild(nameSpan);

    const def = MEMBER_MAP.get((child.type || "").toLowerCase());
    if (def) {
      const badge = document.createElement("span");
      badge.className = "phasek4docfx-flat-toc-badge";
      badge.textContent = def.badge;
      badge.title = def.label;
      a.appendChild(badge);
    }

    li.appendChild(a);
    list.appendChild(li);
    childRows.push({ li, name: child.name.toLowerCase() });
  }

  wrapper.appendChild(list);

  const updateLastVisible = () => {
    let last = null;
    for (const row of childRows) {
      row.li.classList.remove("is-last-visible");
      if (row.li.style.display !== "none") {
        last = row.li;
      }
    }
    if (last) {
      last.classList.add("is-last-visible");
    }
  };
  updateLastVisible();

  filterInput.addEventListener("input", () => {
    const q = filterInput.value.trim().toLowerCase();
    for (const row of childRows) {
      row.li.style.display = !q || row.name.includes(q) ? "" : "none";
    }
    updateLastVisible();
  });

  // Replace DocFX's lit-html rendered #toc cleanly and keep it applied after docfx.ready
  document.documentElement.setAttribute("data-phasek4docfx-flat-toc", "true");
  const mount = () => {
    if (tocEl.childNodes.length !== 1 || tocEl.firstChild !== wrapper) {
      tocEl.replaceChildren(wrapper);
    }
  };
  mount();

  const observer = new MutationObserver(() => {
    if (tocEl.childNodes.length !== 1 || tocEl.firstChild !== wrapper) {
      mount();
    }
  });
  observer.observe(tocEl, { childList: true });
  setTimeout(() => observer.disconnect(), 5000);
}

async function resolveApiLandingTarget(item, navBaseUrl) {
  const tocHref = item.tocHref ? new URL(item.tocHref, navBaseUrl) : null;
  const itemHref = item.href ? new URL(item.href, navBaseUrl) : null;
  const baseDir = tocHref
    ? new URL(".", tocHref)
    : itemHref
      ? new URL(".", itemHref)
      : null;
  if (!baseDir) return null;

  const indexCandidate = new URL("index.html", baseDir).href;
  const cacheKey = `phasek4docfx:apiIndexExists:${indexCandidate}`;
  let exists = null;
  try {
    exists = sessionStorage.getItem(cacheKey);
  } catch (_) {}

  if (exists === null) {
    try {
      const res = await fetch(indexCandidate, { method: "HEAD" });
      exists = res.ok ? "1" : "0";
    } catch (_) {
      exists = "0";
    }
    try {
      sessionStorage.setItem(cacheKey, exists);
    } catch (_) {}
  }

  if (exists === "1") {
    return indexCandidate;
  }
  if (itemHref) {
    itemHref.searchParams.set("namespaces", "1");
    return itemHref.href;
  }
  return null;
}

async function rewriteApiNavbarLinks() {
  const navRel = getMeta("docfx:navrel");
  if (!navRel) return;

  const navUrl = new URL(navRel.replace(/\.html$/i, ".json"), window.location.href);
  let navData;
  try {
    const res = await fetch(navUrl);
    if (!res.ok) return;
    navData = await res.json();
  } catch (_) {
    return;
  }

  const navItems = navData && Array.isArray(navData.items) ? navData.items : [];
  const flatItems = navItems.flatMap((it) => (Array.isArray(it.items) ? it.items : [it]));
  const apiEntries = flatItems.filter((it) => {
    if (!it || !it.href) return false;
    const tocHref = (it.tocHref || "").toLowerCase();
    const href = (it.href || "").toLowerCase();
    return /(^|\/)api\/toc\.html$/i.test(tocHref) || /(^|\/)api\//i.test(href);
  });

  if (apiEntries.length === 0) return;

  const rewrites = [];
  for (const entry of apiEntries) {
    const origHref = new URL(entry.href, navUrl).href;
    const targetHref = await resolveApiLandingTarget(entry, navUrl);
    if (targetHref) {
      rewrites.push({ origHref, targetHref });
    }
  }
  if (rewrites.length === 0) return;

  const applyToNavbar = () => {
    const navbar = document.getElementById("navbar");
    if (!navbar) return false;
    const links = Array.from(navbar.querySelectorAll("a.nav-link"));
    if (links.length === 0) return false;

    for (const link of links) {
      const linkHref = new URL(link.getAttribute("href") || "", window.location.href).href;
      const match = rewrites.find((r) => r.origHref === linkHref || r.targetHref === linkHref);
      if (match) {
        link.setAttribute("href", match.targetHref);
      }
    }
    return true;
  };

  applyToNavbar();
  const navbarEl = document.getElementById("navbar");
  if (navbarEl) {
    const obs = new MutationObserver(() => {
      applyToNavbar();
    });
    obs.observe(navbarEl, { childList: true, subtree: true });
  }
}

export async function applyReworkedApiLayout(config) {
  if (!config || !config.reworkedApiLayout) return;

  // Rewrite navbar API links on all pages so clicking "API" opens the Namespaces Explorer
  rewriteApiNavbarLinks();

  const tocRel = getMeta("docfx:tocrel");
  if (!tocRel) return;

  const tocUrl = new URL(tocRel.replace(/\.html$/i, ".json"), window.location.href);
  let tocData;
  try {
    const res = await fetch(tocUrl);
    if (!res.ok) return;
    tocData = await res.json();
  } catch (_) {
    return;
  }

  const items = tocData && Array.isArray(tocData.items) ? tocData.items : [];
  if (!isApiToc(items, tocUrl)) return;

  const namespaces = collectNamespaces(items, tocUrl);
  if (namespaces.length === 0) return;

  const isLanding = document.documentElement.getAttribute("data-phasek4docfx-api-landing") === "true" ||
    getMeta("phasek4docfx:api-landing") === "true";

  if (isLanding) {
    document.documentElement.setAttribute("data-phasek4docfx-api-landing", "true");
    await renderNamespacesLanding(namespaces);
    return;
  }

  const activeNs = findActiveNamespace(namespaces);
  if (activeNs) {
    renderFlattenedToc(activeNs);
  }
}
