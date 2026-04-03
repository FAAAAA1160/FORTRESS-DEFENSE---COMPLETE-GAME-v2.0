using UnityEngine;
using System.Collections;
using UnityEngine.Advertisements;

public enum WatchAdResult { Finished, Failed, Skipped}
public class UnityAds : MonoBehaviour, IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
{
    //delegate   ()
    public delegate void RewardedAdResult(WatchAdResult result);

    //event  
    public static event RewardedAdResult AdResult;

    public static UnityAds Instance;

    [Header("UNITY AD SETUP")]
    public string UNITY_ANDROID_ID = "1486550";
    public string UNITY_IOS_ID = "1486551";
    public bool isTestMode = true;

    private string placementId_Normal = "video";
    private string placementId_Rewarded = "rewardedVideo";

    private void Awake()
    {
        if (UnityAds.Instance != null)
        {
            Destroy(gameObject);
            return; 
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    void Start()
    {
        string gameId = "";
#if UNITY_IOS
		gameId = UNITY_IOS_ID;
#elif UNITY_ANDROID
        gameId = UNITY_ANDROID_ID;
#endif
        if (Advertisement.isSupported)
        {
            Advertisement.Initialize(gameId, isTestMode, this);
        }
    }

    public void OnInitializationComplete()
    {
        Debug.Log("Unity Ads initialization complete.");
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.Log($"Unity Ads initialization failed: {error} - {message}");
    }

    #region NORMAL AD
    public void ShowNormalAd()
    {
        Advertisement.Load(placementId_Normal, this);
    }

    public bool ForceShowNormalAd()
    {
        Advertisement.Load(placementId_Normal, this);
        return true;
    }

    #endregion

    #region REWARD AD
    public bool isRewardedAdReady()
    {
        return Advertisement.isInitialized;
    }

    public void ShowRewardVideo()
    {
        ShowRewardedAd();
    }

    private void ShowRewardedAd()
    {
        if (!allowWatch)
            return;

        Advertisement.Load(placementId_Rewarded, this);
        allowWatch = false;
    }

    bool allowWatch = true;
    #endregion

    #region IUnityAdsLoadListener
    public void OnUnityAdsAdLoaded(string placementId)
    {
        Debug.Log($"Ad loaded: {placementId}");
        
        if (!Advertisement.isShowing)
        {
            Advertisement.Show(placementId, this);
        }
    }

    public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
    {
        Debug.Log($"Ad failed to load: {placementId} - {error} - {message}");
        allowWatch = true;
        
        if (AdResult != null)
        {
            AdResult(WatchAdResult.Failed);
        }
    }
    #endregion

    #region IUnityAdsShowListener
    public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
    {
        Debug.Log($"Ad show failed: {placementId} - {error} - {message}");
        allowWatch = true;
        
        if (AdResult != null)
        {
            AdResult(WatchAdResult.Failed);
        }
    }

    public void OnUnityAdsShowStart(string placementId)
    {
        Debug.Log($"Ad started: {placementId}");
    }

    public void OnUnityAdsShowClick(string placementId)
    {
        Debug.Log($"Ad clicked: {placementId}");
    }

    public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
    {
        Debug.Log($"Ad completed: {placementId} - {showCompletionState}");
        allowWatch = true;

        if (AdResult != null)
        {
            switch (showCompletionState)
            {
                case UnityAdsShowCompletionState.COMPLETED:
                    AdResult(WatchAdResult.Finished);
                    break;
                case UnityAdsShowCompletionState.SKIPPED:
                    AdResult(WatchAdResult.Skipped);
                    break;
                default:
                    AdResult(WatchAdResult.Failed);
                    break;
            }
        }
    }
    #endregion
}
