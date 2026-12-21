using System.Collections;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace Downbeat
{
    /// <summary>
    /// Requests a 72 Hz display refresh rate at startup (Quest 2 and Quest 3 both support it)
    /// through the Meta Quest Display Utilities OpenXR feature, then logs the rate the headset reports.
    /// </summary>
    public sealed class RefreshRate : MonoBehaviour
    {
        const float TargetHz = 72f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() => new GameObject(nameof(RefreshRate)).AddComponent<RefreshRate>();

        IEnumerator Start()
        {
            // XR starts before the first scene loads, but the display may need a frame to come up.
            XRDisplaySubsystem display = null;
            for (int i = 0; i < 60 && display == null; i++)
            {
                var settings = XRGeneralSettings.Instance;
                var loader = settings != null && settings.Manager != null ? settings.Manager.activeLoader : null;
                var d = loader != null ? loader.GetLoadedSubsystem<XRDisplaySubsystem>() : null;
                if (d != null && d.running) display = d;
                else yield return null;
            }

            if (display == null)
            {
                Debug.Log("[RefreshRate] No running XR display; refresh rate not requested.");
                Destroy(gameObject);
                yield break;
            }

            float chosen = 0f;
            if (display.TryGetSupportedDisplayRefreshRates(Allocator.Temp, out var rates))
            {
                foreach (var r in rates)
                    if (Mathf.Abs(r - TargetHz) < 0.5f) chosen = r;
                Debug.Log($"[RefreshRate] Supported: {string.Join(", ", rates)} Hz");
                rates.Dispose();
            }

            bool requested = chosen > 0f && display.TryRequestDisplayRefreshRate(chosen);
            Debug.Log($"[RefreshRate] Request {TargetHz} Hz: {(requested ? "sent" : "failed")}");

            // The runtime applies the change on a later frame.
            yield return new WaitForSecondsRealtime(1f);
            if (display.TryGetDisplayRefreshRate(out float current))
                Debug.Log($"[RefreshRate] Current display refresh rate: {current} Hz");

            Destroy(gameObject);
        }
    }
}
