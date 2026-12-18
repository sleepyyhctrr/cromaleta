/*
 * Cromaleta Packs — client-side .cromapack pre-flight checks and issue builder.
 * This is intentionally a fast, friendly subset of the real engine validation.
 * The authoritative check still runs in CI with Cromaleta's Studio.Art (Design.Validate).
 */
(function (global) {
  'use strict';

  const MAX_PACK_BYTES = 32 * 1024 * 1024;
  const MAX_DESIGNS = 256;
  const HEX = /^#[0-9A-Fa-f]{6}$/;
  const NUMERIC_PATH = /^[MmLlHhVvCcSsQqTtAaZz0-9+., \r\n\t-]+$/;
  const PNG_MAGIC = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
  const CATEGORY_LABELS = {
    craft: 'Craft',
    dev: 'Development',
    elemental: 'Elemental',
    essentials: 'Essentials',
    life: 'Everyday',
    retro: 'Retro & Play',
    study: 'Study',
    creative: 'Creative',
    home: 'Home',
    finance: 'Finance',
    seasonal: 'Seasonal',
    other: 'Community'
  };
  const ENUM_LIMITS = {
    GlyphStyle: 2,
    Fill: 2,
    Texture: 12,
    Shape: 84,
    Finish: 3,
    Effect: 3
  };

  function isObject(value) {
    return value !== null && typeof value === 'object' && !Array.isArray(value);
  }

  function isInteger(value) {
    return typeof value === 'number' && Number.isInteger(value);
  }

  function checkRange(value, min, max) {
    return typeof value === 'number' && Number.isFinite(value) && value >= min && value <= max;
  }

  function decodeBase64Length(value) {
    const clean = value.replace(/\s+/g, '');
    if (clean.length === 0 || clean.length % 4 !== 0 || !/^[A-Za-z0-9+/]+={0,2}$/.test(clean)) return -1;
    const padding = clean.endsWith('==') ? 2 : clean.endsWith('=') ? 1 : 0;
    return (clean.length / 4) * 3 - padding;
  }

  function hasPngSignature(value) {
    try {
      const binary = typeof atob === 'function' ? atob(value.slice(0, 24)) : '';
      if (binary.length < 8) return false;
      for (let i = 0; i < PNG_MAGIC.length; i++) {
        if (binary.charCodeAt(i) !== PNG_MAGIC[i]) return false;
      }
      return true;
    } catch {
      return false;
    }
  }

  function validatePlacement(value, label) {
    if (!isObject(value)) return label + ' must be an object';
    if (value.X !== undefined && !checkRange(value.X, -128, 128)) return label + ': X must be between -128 and 128';
    if (value.Y !== undefined && !checkRange(value.Y, -128, 128)) return label + ': Y must be between -128 and 128';
    if (value.Scale !== undefined && !checkRange(value.Scale, 0.1, 3)) return label + ': Scale must be between 0.1 and 3';
    if (value.Angle !== undefined && !checkRange(value.Angle, -360, 360)) return label + ': Angle must be between -360 and 360';
    if (value.Opacity !== undefined && !checkRange(value.Opacity, 0, 1)) return label + ': Opacity must be between 0 and 1';
    if (value.Visible !== undefined && typeof value.Visible !== 'boolean') return label + ': Visible must be true or false';
    return null;
  }

  function validateFace(value, label) {
    if (!isObject(value)) return label + ' must be an object';
    if (value.Tilt !== undefined && !checkRange(value.Tilt, -12, 12)) return label + ': Tilt must be between -12 and 12';
    if (value.Corners !== undefined && value.Corners !== null) {
      if (!Array.isArray(value.Corners) || value.Corners.length !== 4 || value.Corners.some(n => !checkRange(n, 0, 36))) {
        return label + ': Corners must contain four numbers between 0 and 36';
      }
    }
    if (value.Bevel !== undefined && typeof value.Bevel !== 'boolean') return label + ': Bevel must be true or false';
    return null;
  }

  function validateStamp(value, label) {
    if (!isObject(value)) return label + ' must be an object';
    if (value.Mode !== undefined && (!isInteger(value.Mode) || value.Mode < 0 || value.Mode > 3)) return label + ': invalid Mode';
    if (value.Shape !== undefined && (!isInteger(value.Shape) || value.Shape < 0 || value.Shape > 5)) return label + ': invalid Shape';
    if (value.Size !== undefined && !checkRange(value.Size, 8, 200)) return label + ': Size must be between 8 and 200';
    if (value.X !== undefined && !checkRange(value.X, 0, 256)) return label + ': X must be between 0 and 256';
    if (value.Y !== undefined && !checkRange(value.Y, 0, 256)) return label + ': Y must be between 0 and 256';
    if (value.Rotation !== undefined && !checkRange(value.Rotation, -180, 180)) return label + ': Rotation must be between -180 and 180';
    return null;
  }

  function validateDesign(design, index) {
    const fallbackName = 'Design ' + (index + 1);
    if (!isObject(design)) return { index, error: fallbackName + ': expected a design object' };
    const label = 'Design ' + (index + 1) + (typeof design.English === 'string' && design.English.trim() ? ' (“' + design.English.trim() + '”)' : '');
    const fail = message => ({ index, error: label + ': ' + message });

    if (design.Name !== undefined && (typeof design.Name !== 'string' || design.Name.length < 1 || design.Name.length > 80)) {
      return fail('Name must be 1–80 characters');
    }
    if (design.English !== undefined && (typeof design.English !== 'string' || design.English.length < 1 || design.English.length > 80)) {
      return fail('English must be 1–80 characters');
    }
    if (design.Collection !== undefined && (typeof design.Collection !== 'string' || design.Collection.length > 48)) {
      return fail('Collection must be at most 48 characters');
    }
    for (const key of ['Color', 'End', 'Ink']) {
      if (design[key] !== undefined && (typeof design[key] !== 'string' || !HEX.test(design[key]))) {
        return fail(key + ' must be a #RRGGBB color');
      }
    }
    if (design.Middle !== undefined && design.Middle !== null && (typeof design.Middle !== 'string' || !HEX.test(design.Middle))) {
      return fail('Middle must be a #RRGGBB color or null');
    }
    for (const [key, max] of Object.entries(ENUM_LIMITS)) {
      if (design[key] !== undefined && (!isInteger(design[key]) || design[key] < 0 || design[key] > max)) {
        return fail(key + ' has an unknown value');
      }
    }
    for (const [key, min, max] of [['Stop', 0, 1], ['Shadow', 0, 1], ['Light', 0, 1], ['Opacity', 0, 1], ['Angle', -360, 360], ['Flap', -30, 30], ['Tab', -50, 50], ['Edge', 0, 12]]) {
      if (design[key] !== undefined && !checkRange(design[key], min, max)) {
        return fail(key + ' must be between ' + min + ' and ' + max);
      }
    }
    if (design.Label !== undefined && (typeof design.Label !== 'string' || design.Label.length > 10)) return fail('Label must be at most 10 characters');
    if (design.Badge !== undefined && design.Badge !== null && typeof design.Badge !== 'string') return fail('Badge must be text');
    if (design.Symbol !== undefined && (typeof design.Symbol !== 'string' || design.Symbol.length === 0 || design.Symbol.length > 64)) return fail('Symbol is missing or invalid');
    if (design.Outline !== undefined) {
      if (typeof design.Outline !== 'string' || design.Outline.length === 0 || design.Outline.length > 8000 || !NUMERIC_PATH.test(design.Outline)) {
        return fail('Outline must be a simple SVG path (max 8000 characters)');
      }
    }
    if (design.Order !== undefined) {
      if (!Array.isArray(design.Order) || design.Order.length !== 4 || design.Order.some(v => !isInteger(v) || v < 0 || v > 3) || new Set(design.Order).size !== 4) {
        return fail('Order must contain each layer exactly once');
      }
    }
    if (design.Positions !== undefined) {
      if (!Array.isArray(design.Positions) || design.Positions.length !== 4) return fail('Positions must contain four placements');
      for (let i = 0; i < 4; i++) {
        const error = validatePlacement(design.Positions[i], 'Positions[' + i + ']');
        if (error) return fail(error);
      }
    }
    if (design.Stamps !== undefined) {
      if (!Array.isArray(design.Stamps) || design.Stamps.length > 8) return fail('Stamps cannot exceed 8 entries');
      for (let i = 0; i < design.Stamps.length; i++) {
        const error = validateStamp(design.Stamps[i], 'Stamps[' + i + ']');
        if (error) return fail(error);
      }
    }
    if (design.Front !== undefined) {
      const error = validateFace(design.Front, 'Front');
      if (error) return fail(error);
    }
    if (design.Rear !== undefined) {
      const error = validateFace(design.Rear, 'Rear');
      if (error) return fail(error);
    }
    if (design.Image !== undefined && design.Image !== null) {
      if (typeof design.Image !== 'string') return fail('Image must be an embedded PNG');
      const bytes = decodeBase64Length(design.Image);
      if (bytes < 24 || bytes > 4000000) return fail('Embedded image must be a PNG under 4 MB');
      if (!hasPngSignature(design.Image)) return fail('Embedded image is not a valid PNG');
    }
    return null;
  }

  function summarizeDesign(design) {
    const source = isObject(design) ? design : {};
    return {
      name: typeof source.Name === 'string' ? source.Name : 'Aurora',
      english: typeof source.English === 'string' ? source.English : (typeof source.Name === 'string' ? source.Name : 'Aurora'),
      collection: typeof source.Collection === 'string' ? source.Collection : 'Studio',
      color: typeof source.Color === 'string' && HEX.test(source.Color) ? source.Color : '#AB93FF',
      end: typeof source.End === 'string' && HEX.test(source.End) ? source.End : '#6540DE'
    };
  }

  function validatePack(designs) {
    if (!Array.isArray(designs)) {
      return { ok: false, error: 'A .cromapack file must be a JSON array of designs.' };
    }
    if (designs.length < 1 || designs.length > MAX_DESIGNS) {
      return { ok: false, error: 'A pack needs between 1 and ' + MAX_DESIGNS + ' designs (found ' + designs.length + ').' };
    }
    for (let i = 0; i < designs.length; i++) {
      const problem = validateDesign(designs[i], i);
      if (problem) return { ok: false, error: problem.error };
    }
    return { ok: true, count: designs.length, designs: designs.map(summarizeDesign) };
  }

  function parsePackText(text) {
    if (typeof text !== 'string' || text.trim().length === 0) {
      return { ok: false, error: 'The file is empty.' };
    }
    let data;
    try {
      data = JSON.parse(text);
    } catch (error) {
      return { ok: false, error: 'This is not valid JSON. Export the pack again from Cromaleta (Presets → Export).' };
    }
    return validatePack(data);
  }

  function formatBytes(bytes) {
    if (!Number.isFinite(bytes)) return '';
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(bytes < 10240 ? 1 : 0) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
  }

  function cleanText(value, max) {
    return String(value == null ? '' : value).replace(/\s+/g, ' ').trim().slice(0, max);
  }

  function normalizeTags(tags) {
    const list = Array.isArray(tags) ? tags : String(tags || '').split(/[,\n;]+/);
    const seen = new Set();
    const result = [];
    for (const raw of list) {
      const tag = cleanText(raw, 24).replace(/^#/, '');
      if (!tag) continue;
      const key = tag.toLocaleLowerCase();
      if (seen.has(key)) continue;
      seen.add(key);
      result.push(tag);
      if (result.length === 8) break;
    }
    return result;
  }

  function buildIssue(meta) {
    const name = cleanText(meta.name, 80);
    const description = cleanText(meta.description, 400);
    const author = cleanText(meta.author, 60);
    const category = CATEGORY_LABELS[meta.category] ? meta.category : 'other';
    const tags = normalizeTags(meta.tags);
    const title = '[Pack] ' + name;
    const body = [
      '<!-- cromaleta-pack-submission:v1 -->',
      '### Pack name',
      name,
      '',
      '### Description',
      description,
      '',
      '### Author',
      author,
      '',
      '### Category',
      CATEGORY_LABELS[category],
      '',
      '### Tags',
      tags.join(', '),
      '',
      '### Pack file',
      '_Attach your .cromapack file here: drag & drop it into this text box, or create the issue and attach it in a comment. A maintainer validates and renders it with Cromaleta\'s real engine._',
      ''
    ].join('\n');
    // No `labels` query parameter: GitHub rejects it with 404 for users without
    // label permissions. The submission workflow applies the label itself.
    const params = new URLSearchParams({ title, body });
    return {
      title,
      body,
      url: 'https://github.com/sleepyyhctrr/cromaleta/issues/new?' + params.toString(),
      meta: { name, description, author, category, tags }
    };
  }

  const api = {
    MAX_PACK_BYTES,
    MAX_DESIGNS,
    validatePack,
    validateDesign,
    parsePackText,
    formatBytes,
    buildIssue,
    normalizeTags,
    CATEGORY_LABELS
  };

  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  global.CromaPack = api;
})(typeof globalThis !== 'undefined' ? globalThis : this);
