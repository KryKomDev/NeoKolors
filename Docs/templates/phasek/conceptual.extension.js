var phasek4docfx = require("./phasek4docfx.common.js");

exports.preTransform = function (model) {
  return model;
};

exports.postTransform = function (model) {
  model = phasek4docfx.applyCommon(model);
  if (!model) return model;

  var path = model._path ? String(model._path).replace(/\\/g, "/") : "";
  var isApiIndex = /(^|\/)api\/index\.html$/i.test(path);

  if (model._reworkedApiLayout && (isApiIndex || model.layout === "namespaces")) {
    model._phasek4docfxApiLanding = true;
    model._disableToc = true;
    model._disableAffix = true;
  }

  return model;
};
