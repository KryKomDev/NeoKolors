var phasek4docfx = require("./phasek4docfx.common.js");

exports.preTransform = function (model) {
  return model;
};

exports.postTransform = function (model) {
  return phasek4docfx.applyCommon(model);
};
