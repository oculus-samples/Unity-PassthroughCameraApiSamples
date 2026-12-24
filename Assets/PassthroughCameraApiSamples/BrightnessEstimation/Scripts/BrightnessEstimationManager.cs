// Copyright (c) Meta Platforms, Inc. and affiliates.

using System.Collections.Generic;
using Meta.XR;
using Meta.XR.Samples;
using UnityEngine;
using UnityEngine.Events;

namespace PassthroughCameraSamples.BrightnessEstimation
{
    [MetaCodeSample("PassthroughCameraApiSamples-BrightnessEstimation")]
    public class BrightnessEstimationManager : MonoBehaviour
    {
        [SerializeField] private PassthroughCameraAccess m_cameraAccess;
        [SerializeField] private float m_refreshTime = 0.05f;
        [SerializeField][Range(1, 100)] private int m_bufferSize = 10;
        [SerializeField] private UnityEvent<float> m_onBrightnessChange;
        [SerializeField] private UnityEngine.UI.Text m_debugger;

        private static readonly float[] s_sRgbToLinear = CreateSrgbToLinearLut();

        private float m_refreshCurrentTime = 0.0f;
        private List<float> m_brightnessVals = new();

        private static float[] CreateSrgbToLinearLut()
        {
            var lut = new float[256];
            for (var i = 0; i < 256; i++)
            {
                var c = i / 255.0f;
                lut[i] = c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
            }
            return lut;
        }

        private void Update()
        {
            if (m_cameraAccess.IsPlaying)
            {
                if (!IsWaiting())
                {
                    m_debugger.text = GetRoomAmbientLight();
                    m_onBrightnessChange?.Invoke(GetGlobalBrigthnessLevel());
                }
            }
            else
            {
                m_debugger.text = OVRPermissionsRequester.IsPermissionGranted(OVRPermissionsRequester.Permission.PassthroughCameraAccess) ? "Permission granted." : "No permission granted.";
            }
        }

        /// <summary>
        /// Estimate the Brightness Level using a Texture2D
        /// </summary>
        /// <returns>String data for debugging purposes</returns>
        private string GetRoomAmbientLight()
        {
            m_refreshCurrentTime = m_refreshTime;
            var pixels = m_cameraAccess.GetColors();
            if (pixels.Length == 0)
            {
                return "Waiting for camera frames...";
            }

            const int STRIDE = 4;
            var linearLuminanceSum = 0.0f;
            var sampleCount = 0;

            for (int i = 0, len = pixels.Length; i < len; i += STRIDE)
            {
                var p = pixels[i];
                var r = s_sRgbToLinear[p.r];
                var g = s_sRgbToLinear[p.g];
                var b = s_sRgbToLinear[p.b];
                linearLuminanceSum += 0.2126f * r + 0.7152f * g + 0.0722f * b;
                sampleCount++;
            }

            var linearY = linearLuminanceSum / sampleCount;

            // Convert average linear luminance back to perceptual sRGB-like 0..100 scale
            // so it matches BrightnessEstimationDebugger's [Range(0, 100)] thresholds.
            var perceptualY = linearY <= 0.0031308f
                ? linearY * 12.92f
                : 1.055f * Mathf.Pow(linearY, 1.0f / 2.4f) - 0.055f;
            var brightnessLevel = perceptualY * 100.0f;

            m_brightnessVals.Add(brightnessLevel);
            if (m_brightnessVals.Count > m_bufferSize)
            {
                m_brightnessVals.RemoveAt(0);
            }

            return $"Current brightness level: {brightnessLevel:F1}\nGlobal value: {GetGlobalBrigthnessLevel():F1}";
        }

        /// <summary>
        /// Return true if the waiting time is bigger than zero.
        /// </summary>
        /// <returns>True or False</returns>
        private bool IsWaiting()
        {
            m_refreshCurrentTime -= Time.deltaTime;
            return m_refreshCurrentTime > 0.0f;
        }

        /// <summary>
        /// Get the average Brightness level based on the buffer size.
        /// </summary>
        /// <returns>Average brightness level (float)</returns>
        private float GetGlobalBrigthnessLevel()
        {
            if (m_brightnessVals.Count == 0)
            {
                return -1;
            }

            var sum = 0.0f;
            foreach (var b in m_brightnessVals)
            {
                sum += b;
            }
            return sum / m_brightnessVals.Count;
        }
    }
}