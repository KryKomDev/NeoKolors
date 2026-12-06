var phasek4docfx = require("./phasek4docfx.common.js");

exports.transform = function (model) {
  model = phasek4docfx.applyCommon(model);
  if (!model) return model;
  var nsUid = phasek4docfx.resolveNamespaceUid(model);
  if (nsUid) {
    model._phasek4docfxNamespaceUid = nsUid;
  }
  return model;
};
