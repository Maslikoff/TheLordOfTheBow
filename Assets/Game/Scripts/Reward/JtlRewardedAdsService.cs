using Cysharp.Threading.Tasks;
using JTLStudio.SDK;

namespace Game.Scripts.Reward
{
    public class JtlRewardedAdsService : IRewardedAdsService
    {
        public bool IsBusy { get; private set; }

        public async UniTask<RewardAdResult> ShowAsync(string rewardId)
        {
            if (IsBusy || IsSdkShowingAd())
            {
                return RewardAdResult.Busy;
            }

            if (JTLSDK.IsCreated == false || JTLSDK.Ads.IsRewardedSupported == false)
            {
                return RewardAdResult.NotReady;
            }

            IsBusy = true;
            var completion = new UniTaskCompletionSource<RewardAdResult>();

            try
            {
                JTLSDK.Ads.ShowRewarded(rewardId, result => completion.TrySetResult(ConvertResult(result)));
                return await completion.Task;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private bool IsSdkShowingAd()
        {
            return JTLSDK.IsCreated && JTLSDK.Ads.IsShowing;
        }

        private RewardAdResult ConvertResult(AdResult result)
        {
            switch (result)
            {
                case AdResult.Rewarded:
                    return RewardAdResult.Granted;
                case AdResult.Shown:
                case AdResult.Closed:
                case AdResult.NotShown:
                    return RewardAdResult.ClosedWithoutReward;
                case AdResult.NotReady:
                case AdResult.NotSupported:
                    return RewardAdResult.NotReady;
                default:
                    return RewardAdResult.Error;
            }
        }
    }
}
