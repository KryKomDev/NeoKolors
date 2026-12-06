// Shared build-time helpers for PhaseK4docfx DocFX template extensions.

function normalizeCustomCallouts(raw) {
  if (!raw || typeof raw.length !== "number") {
    return [];
  }
  var result = [];
  for (var i = 0; i < raw.length; i++) {
    var item = raw[i];
    if (!item || !item.name) continue;
    result.push({
      name: String(item.name),
      heading: item.heading ? String(item.heading) : String(item.name),
      color: item.color ? String(item.color) : "#610f7f",
      icon: item.icon ? String(item.icon) : "info"
    });
  }
  return result;
}

exports.applyCommon = function (model) {
  if (!model) return model;

  var config = {
    accentColor: model._accentColor ? String(model._accentColor) : "#cba6f7",
    reworkedApiLayout: Boolean(model._reworkedApiLayout),
    calloutHeadings: {
      NOTE: model._calloutNoteHeading ? String(model._calloutNoteHeading) : null,
      TIP: model._calloutTipHeading ? String(model._calloutTipHeading) : null,
      IMPORTANT: model._calloutImportantHeading ? String(model._calloutImportantHeading) : null,
      WARNING: model._calloutWarningHeading ? String(model._calloutWarningHeading) : null,
      CAUTION: model._calloutCautionHeading ? String(model._calloutCautionHeading) : null
    },
    customCallouts: normalizeCustomCallouts(model._customCallouts)
  };

  model._phasek4docfxConfigJson = JSON.stringify(config).replace(/</g, "\\u003c");
  model._phasek4docfxAccentColor = config.accentColor;
  model._phasek4docfxHasCustomLogo = Boolean(model._appLogoPath);
  model._phasek4docfxHasCustomFavicon = Boolean(model._appFaviconPath);

  if (config.reworkedApiLayout && model.layout === "namespaces") {
    model._phasek4docfxApiLanding = true;
    model._disableToc = true;
    model._disableAffix = true;
  }

  return model;
};

exports.resolveNamespaceUid = function (model) {
  if (!model) return "";
  if (model.isNamespace || (model.type && String(model.type).toLowerCase() === "namespace")) {
    return model.uid ? String(model.uid) : "";
  }
  if (model.namespace) {
    if (typeof model.namespace === "string") {
      return model.namespace;
    }
    if (model.namespace.uid) {
      return String(model.namespace.uid);
    }
    if (model.namespace.specName && model.namespace.specName[0] && model.namespace.specName[0].uid) {
      return String(model.namespace.specName[0].uid);
    }
  }
  return "";
};
