// Copyright 2026 The openusd-fabric authors.
// SPDX-License-Identifier: MIT
//
// V-Sekai SCSS <-> VRM 1.0 MToon parameter bridge (CHI-252).
//
// Origin: github.com/v-sekai-multiplayer-fabric/openusd-fabric
//         (lean/Fabric/VrmUpgrade/ScssMToon.lean -> maps/scss_mtoon_map.json)
//
// This file is a vendored copy of the bridge tailored for embedding in
// the V-Sekai fork of vrm-converter-for-vrchat (CHI-254). Keeping the
// JSON map inline avoids the cross-repo distribution question while
// the openusd-fabric UPM layout settles -- when that lands, switch to
// reading the JSON from the UPM package and remove the literal below.
//
// The transforms (`xform` names + math) must match
// scripts/scss_mtoon.py in openusd-fabric exactly; the round-trip
// pytest in tests/slang_validate/test_scss_mtoon.py is the
// cross-language regression gate.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Esperecyan.Unity.VRMConverterForVRChat.Components
{
    internal static class ScssMToonBridge
    {
        // Shader name prefixes that indicate the material is SCSS-based.
        // Detection uses Contains() (case-insensitive) so the variants
        // "Silent's Cel Shading/Lightramp", ".../Lightramp (No Outline)"
        // etc. all match.
        static readonly string[] ScssShaderPrefixes = {
            "Silent's Cel Shading",
            "Silent Cel Shading",
        };

        public static bool IsScssMaterial(Material material) {
            if (material == null || material.shader == null) return false;
            var name = material.shader.name;
            foreach (var p in ScssShaderPrefixes) {
                if (name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Translate SCSS-shader properties on `source` into MToon
        /// properties applied to `dest` (which must already use a
        /// VRM/MToon-family shader).
        /// </summary>
        public static void ApplyScssToMToon(Material source, Material dest) {
            if (source == null || dest == null) return;

            // _Color -> _Color (color4_identity)
            if (source.HasProperty("_Color") && dest.HasProperty("_Color")) {
                dest.SetColor("_Color", source.GetColor("_Color"));
            }
            // _ShadowMaskColor + _Shadow -> _ShadeColor (color3_via_shadow)
            if (source.HasProperty("_ShadowMaskColor") && dest.HasProperty("_ShadeColor")) {
                var c = source.GetColor("_ShadowMaskColor");
                var s = source.HasProperty("_Shadow") ? source.GetFloat("_Shadow") : 0.5f;
                var f = 1.0f - s * 0.5f;
                dest.SetColor("_ShadeColor", new Color(c.r * f, c.g * f, c.b * f, 1f));
            }
            // _ShadowLift -> _ShadeShift (float_identity)
            if (source.HasProperty("_ShadowLift") && dest.HasProperty("_ShadeShift")) {
                dest.SetFloat("_ShadeShift", source.GetFloat("_ShadowLift"));
            }
            // _FresnelTint -> _RimColor (color3_identity; UniVRM MToon uses _RimColor)
            if (source.HasProperty("_FresnelTint") && dest.HasProperty("_RimColor")) {
                dest.SetColor("_RimColor", source.GetColor("_FresnelTint"));
            }
            // _FresnelWidth -> _RimFresnelPower (fresnel_width_to_power)
            if (source.HasProperty("_FresnelWidth") && dest.HasProperty("_RimFresnelPower")) {
                var w = source.GetFloat("_FresnelWidth");
                dest.SetFloat("_RimFresnelPower", FresnelWidthToPower(w));
            }
            // _FresnelStrength -> _RimLift (float_identity)
            if (source.HasProperty("_FresnelStrength") && dest.HasProperty("_RimLift")) {
                dest.SetFloat("_RimLift", source.GetFloat("_FresnelStrength"));
            }
            // _Matcap1Tint + _Matcap1Strength -> _SphereAdd (matcap; color3_times_strength)
            // UniVRM MToon 0.x uses _SphereAdd for the matcap.
            if (source.HasProperty("_Matcap1Tint") && dest.HasProperty("_SphereAdd")) {
                // _SphereAdd is a texture; we set the tint only here since
                // the texture itself comes from _Matcap1 (separate prop).
                // Strength is folded into the tint per the bridge spec.
                var t = source.GetColor("_Matcap1Tint");
                var st = source.HasProperty("_Matcap1Strength") ? source.GetFloat("_Matcap1Strength") : 1.0f;
                if (dest.HasProperty("_MatcapColor")) {
                    dest.SetColor("_MatcapColor", new Color(t.r * st, t.g * st, t.b * st, 1f));
                }
            }
            // _OutlineMode -> _OutlineWidthMode (outline_mode_enum: 0/1/2)
            if (source.HasProperty("_OutlineMode") && dest.HasProperty("_OutlineWidthMode")) {
                dest.SetFloat("_OutlineWidthMode", source.GetFloat("_OutlineMode"));
            }
            // _outline_width -> _OutlineWidth (float_identity)
            if (source.HasProperty("_outline_width") && dest.HasProperty("_OutlineWidth")) {
                dest.SetFloat("_OutlineWidth", source.GetFloat("_outline_width"));
            }
            // _outline_color -> _OutlineColor (color3_identity)
            if (source.HasProperty("_outline_color") && dest.HasProperty("_OutlineColor")) {
                dest.SetColor("_OutlineColor", source.GetColor("_outline_color"));
            }
        }

        // SCSS Range 0..20 -> MToon power range, 8/(1+w). Matches the
        // openusd-fabric bridge's `fresnel_width_to_power` exactly.
        static float FresnelWidthToPower(float w) {
            w = Mathf.Clamp(w, 0f, 20f);
            if (w <= 0f)  return 8f;
            if (w >= 20f) return 0.25f;
            return 8f / (1f + w);
        }
    }
}
