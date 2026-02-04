using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Unity-side wrapper for the AdCommonUnityPlugin (Android Kotlin plugin).
/// Attach this to a persistent GameObject in your scene.
/// All ad callbacks are received via UnitySendMessage and dispatched via C# events.
/// </summary>
public class AdCommonUnityPlugin : MonoBehaviour
{
    // ─── Singleton ────────────────────────────────────────────────────────────
    public static AdCommonUnityPlugin Instance { get; private set; }

    private AndroidJavaClass _adPlugin;
    private const string PluginClassName = "com.b9default.a1_common_utils.ad.unity.AdCommonUnityPlugin";

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaClass AdPlugin =>
        _adPlugin ??= new AndroidJavaClass(PluginClassName);
#endif

    // ─── Events ──────────────────────────────────────────────────────────────
    // Banner
    public event Action<string> OnBannerCallback;       // "onAdLoaded" | "onAdFailedToLoad" | "onAdClicked"

    // Native
    public event Action<string> OnNativeCallback;       // "onAdLoaded" | "onAdFailedToLoad" | "onAdClicked" | "onNotLoad"

    // Interstitial (AdMob)
    public event Action<string> OnInterstitialCallback; // "onAdLoaded" | "onAdFailedToLoad" | "onAdShowed" | "onAdFailedToShow" | "onAdClicked" | "onAdDismissed" | "onNextAction"

    // Interstitial (FAN – Facebook Audience Network)
    public event Action<string> OnInterstitialFanCallback; // "onNextAction"

    // Reward
    public event Action<string>  OnRewardCallback;      // see reward events below
    public event Action<int, string> OnUserEarnedReward; // amount, type  (parsed from "onUserEarnedReward:amount:type")

    // Reward Interstitial
    public event Action<string>  OnRewardInterstitialCallback;
    public event Action<int, string> OnUserEarnedRewardInterstitial; // amount, type

    // ─── Internal routing keys ───────────────────────────────────────────────
    // These must match the gameObjectName strings passed to the plugin.
    private const string BannerKey               = "AdCommon_Banner";
    private const string NativeKey               = "AdCommon_Native";
    private const string InterstitialKey         = "AdCommon_Interstitial";
    private const string InterstitialFanKey      = "AdCommon_InterstitialFan";
    private const string RewardKey               = "AdCommon_Reward";
    private const string RewardInterstitialKey   = "AdCommon_RewardInterstitial";

    // Single callback method name used for every ad type (the message itself distinguishes the event)
    private const string CallbackMethodName = "OnAdEvent";

    // ─────────────────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Receives EVERY UnitySendMessage routed to this GameObject.
    // The plugin sends: UnitySendMessage(gameObjectName, "OnAdEvent", eventString)
    //   gameObjectName → which ad-type bucket
    //   eventString    → e.g. "onAdLoaded", "onUserEarnedReward:5:coin"
    // ─────────────────────────────────────────────────────────────────────────

    // Called by the Banner / Native / Interstitial keys
    // Unity routes UnitySendMessage to the GameObject whose .name matches.
    // Because we use a single GameObject, we prefix the event with the bucket key
    // via a small trick: we register each key as an alias by naming convention.
    //
    // SIMPLEST approach: use ONE callback method and encode the bucket in the message.
    // We re-implement sendMessageToUnity on Kotlin side or use separate GameObjects.
    //
    // ► Here we keep it simple: each ad-type uses THIS GameObject's name but
    //   a UNIQUE method name per type.  See the method stubs below.

    // ── Banner ──────────────────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from Banner ads.</summary>
    private void OnBannerEvent(string message)
    {
        OnBannerCallback?.Invoke(message);
    }

    // ── Native ──────────────────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from Native ads.</summary>
    private void OnNativeEvent(string message)
    {
        OnNativeCallback?.Invoke(message);
    }

    // ── Interstitial (AdMob) ────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from Interstitial ads.</summary>
    private void OnInterstitialEvent(string message)
    {
        OnInterstitialCallback?.Invoke(message);
    }

    // ── Interstitial FAN ────────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from FAN Interstitial ads.</summary>
    private void OnInterstitialFanEvent(string message)
    {
        OnInterstitialFanCallback?.Invoke(message);
    }

    // ── Reward ──────────────────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from Reward ads.</summary>
    private void OnRewardEvent(string message)
    {
        if (message.StartsWith("onUserEarnedReward:"))
        {
            ParseAndFireReward(message, OnUserEarnedReward);
        }
        else
        {
            OnRewardCallback?.Invoke(message);
        }
    }

    // ── Reward Interstitial ─────────────────────────────────────────────────
    /// <summary>Called by UnitySendMessage from Reward Interstitial ads.</summary>
    private void OnRewardInterstitialEvent(string message)
    {
        if (message.StartsWith("onUserEarnedReward:"))
        {
            ParseAndFireReward(message, OnUserEarnedRewardInterstitial);
        }
        else
        {
            OnRewardInterstitialCallback?.Invoke(message);
        }
    }

    // ─── Parse reward payload ────────────────────────────────────────────────
    // Format: "onUserEarnedReward:{amount}:{type}"
    private static void ParseAndFireReward(string message, Action<int, string> rewardEvent)
    {
        // "onUserEarnedReward:5:coin"  →  parts[1]="5"  parts[2]="coin"
        var parts = message.Split(':');
        if (parts.Length >= 3 && int.TryParse(parts[1], out int amount))
        {
            rewardEvent?.Invoke(amount, parts[2]);
        }
        else
        {
            Debug.LogWarning("[AdCommonUnityPlugin] Could not parse reward message: " + message);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    //  PUBLIC API  – mirrors every @JvmStatic method in the Kotlin plugin
    // ═══════════════════════════════════════════════════════════════════════════

    // ─── BANNER ADS ──────────────────────────────────────────────────────────

    /// <summary>
    /// Load and show an Adaptive Banner ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    /// <param name="gravity">"TOP" or "BOTTOM".</param>
    public void LoadAndShowBannerAdaptive(string rmcfKey, string gravity = "BOTTOM")
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadAndShowAdBannerAdaptive",
            rmcfKey,
            gravity,
            gameObject.name,      // GameObject name → must match this object
            "OnBannerEvent");     // method name on this GameObject
#endif
    }

    /// <summary>
    /// Load and show a Collapsible Banner ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    /// <param name="gravity">"TOP" or "BOTTOM".</param>
    public void LoadAndShowBannerCollapse(string rmcfKey, string gravity = "BOTTOM")
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadAndShowAdBannerCollapse",
            rmcfKey,
            gravity,
            gameObject.name,
            "OnBannerEvent");
#endif
    }

    // ─── NATIVE ADS ──────────────────────────────────────────────────────────

    /// <summary>
    /// Load and show a Native Advanced ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadAndShowNativeAdvance(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadAndShowAdNativeAdvance",
            rmcfKey,
            gameObject.name,
            "OnNativeEvent");
#endif
    }

    // ─── INTERSTITIAL ADS (AdMob) ────────────────────────────────────────────

    /// <summary>
    /// Load an Interstitial ad (does not show it immediately).
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadInterstitialAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadInterstitialAd",
            rmcfKey,
            gameObject.name,
            "OnInterstitialEvent");
#endif
    }

    /// <summary>
    /// Show a previously loaded Interstitial ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void ShowInterstitialAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("showInterstitialAd",
            rmcfKey,
            gameObject.name,
            "OnInterstitialEvent");
#endif
    }

    // ─── INTERSTITIAL ADS (FAN) ──────────────────────────────────────────────

    /// <summary>
    /// Load a Facebook Audience Network Interstitial ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadInterstitialFanAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadInterstitialFanAd",
            rmcfKey,
            gameObject.name,
            "OnInterstitialFanEvent");
#endif
    }

    /// <summary>
    /// Show a previously loaded FAN Interstitial ad.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void ShowInterstitialFanAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("showInterstitialFanAd",
            rmcfKey,
            gameObject.name,
            "OnInterstitialFanEvent");
#endif
    }

    // ─── REWARD ADS ──────────────────────────────────────────────────────────

    /// <summary>
    /// Load a Reward ad (does not show it immediately).
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadRewardAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadRewardAd",
            rmcfKey,
            gameObject.name,
            "OnRewardEvent");
#endif
    }

    /// <summary>
    /// Show a previously loaded Reward ad.
    /// </summary>
    public void ShowRewardAd()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("showRewardAd",
            gameObject.name,
            "OnRewardEvent");
#endif
    }

    /// <summary>
    /// Load AND show a Reward ad in a single call.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadAndShowRewardAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadAndShowRewardAd",
            rmcfKey,
            gameObject.name,
            "OnRewardEvent");
#endif
    }

    // ─── REWARD INTERSTITIAL ADS ─────────────────────────────────────────────

    /// <summary>
    /// Load a Reward Interstitial ad (does not show it immediately).
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadRewardInterstitialAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadRewardInterstitialAd",
            rmcfKey,
            gameObject.name,
            "OnRewardInterstitialEvent");
#endif
    }

    /// <summary>
    /// Show a previously loaded Reward Interstitial ad.
    /// </summary>
    public void ShowRewardInterstitialAd()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("showRewardInterstitialAd",
            gameObject.name,
            "OnRewardInterstitialEvent");
#endif
    }

    /// <summary>
    /// Load AND show a Reward Interstitial ad in a single call.
    /// </summary>
    /// <param name="rmcfKey">Remote config key.</param>
    public void LoadAndShowRewardInterstitialAd(string rmcfKey)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AdPlugin.CallStatic("loadAndShowRewardInterstitialAd",
            rmcfKey,
            gameObject.name,
            "OnRewardInterstitialEvent");
#endif
    }

    // ─── UTILITY ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Check if ads should be displayed based on the current app version.
    /// </summary>
    /// <returns>true if ads are allowed for this version.</returns>
    public bool CheckShowAdByVersion()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return AdPlugin.CallStatic<bool>("checkShowAdByVersion");
#else
        return true;
#endif
    }
}