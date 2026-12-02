using UnityEditor;
using UnityEditor.Build;

namespace SpaceGirl.Tests
{
    internal sealed class CampaignReplayBuild : BuildPlayerProcessor
    {
        /// <summary>Packages the recorded controller route with test players so they can run outside the project.</summary>
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            if ((context.BuildPlayerOptions.options & BuildOptions.IncludeTestAssemblies) != 0)
                context.AddAdditionalPathToStreamingAssets("Tools/Playtests/TwoStageCampaign.json", "TwoStageCampaign.json");
        }
    }
}
