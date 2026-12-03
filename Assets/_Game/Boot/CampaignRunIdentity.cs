using System;

namespace SpaceGirl
{
    /// <summary>Keeps local record eligibility and identity stable from Play through retries and checkpoints.</summary>
    internal readonly struct CampaignRunIdentity
    {
        internal readonly string Id;
        internal readonly bool Eligible;

        /// <summary>Captures a run key and its original eligibility.</summary>
        private CampaignRunIdentity(string id, bool eligible)
        {
            Id = id;
            Eligible = eligible;
        }

        /// <summary>Starts a distinct campaign and excludes developer playback from its local records.</summary>
        internal static CampaignRunIdentity Start(bool replay) => new CampaignRunIdentity(Guid.NewGuid().ToString("N"), !replay);

        /// <summary>Continues a known run. Legacy saves resume gameplay with unverified record eligibility.</summary>
        internal static CampaignRunIdentity Resume(RunCheckpoint save, bool replay)
        {
            if (save.version >= 3 && Guid.TryParseExact(save.runId, "N", out var id))
                return new CampaignRunIdentity(id.ToString("N"), save.recordsEligible && !replay);
            return new CampaignRunIdentity(Guid.NewGuid().ToString("N"), false);
        }
    }
}
