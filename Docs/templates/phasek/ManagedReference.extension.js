var phasek4docfx = require("./phasek4docfx.common.js");

exports.preTransform = function (model) {
  return model;
};

exports.postTransform = function (model) {
  model = phasek4docfx.applyCommon(model);
  if (!model) return model;

  var nsUid = phasek4docfx.resolveNamespaceUid(model);
  if (nsUid) {
    model._phasek4docfxNamespaceUid = nsUid;
  }
  model._phasek4docfxApiKind = model.isNamespace ? "namespace" : "member";

  if (model._reworkedApiLayout && model.isNamespace) {
    model._disableAffix = true;
  }

  return model;
};
