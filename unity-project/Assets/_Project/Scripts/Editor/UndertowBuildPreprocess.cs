#if UNITY_EDITOR
using UnityEditor;
using Undertow.Logic;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Undertow.Editor
{
    /// <summary>
    /// Runs before every player build, including Unity Build Automation. Build Automation works in batch mode,
    /// where the on-open project setup is skipped, so without this step a cloud build ships without the baked
    /// material library (HDRP Lit/Unlit get stripped and the world draws magenta) and without UI/Default
    /// (all code-built UI draws magenta).
    /// </summary>
    class UndertowBuildPreprocess : IPreprocessBuildWithReport
    {
        [MenuItem("Undertow/Test campaign routes")]
        public static void CampaignPreflight()
        {
            for(int route=0;route<16;route++)
            {
                var state=ContentDb.ChapterStartState(1);
                bool give=(route&1)!=0, forgive=(route&2)!=0;
                for(int i=1;i<=4;i++)
                {
                    state.BeginAct(i);
                    if(i==4 && forgive) state.Set("a3_forgave");
                    var act=ContentDb.Act(i);
                    var result=Walkthrough.Run(act,state,new Walkthrough.Options
                        { Act2FollowEcho=(route&4)!=0, Act3Answer=(route&8)!=0, AltarEcho=give });
                    if(!result.Ok || !state.Has(act.EndFlag))
                        throw new BuildFailedException("Campaign route "+route+" act "+i+" "+result);
                    var json=SaveCodec.Encode(state,0,System.DateTime.UtcNow);
                    if(!SaveCodec.TryDecode(json,out state,out _))
                        throw new BuildFailedException("Checkpoint decode failed in act "+i);
                }
                var expected=!give ? EndingId.Undertow : forgive && state.DrawingCount>=4 ? EndingId.Answer : EndingId.Surface;
                if(state.Ending!=expected) throw new BuildFailedException("Ending mismatch on route "+route);
            }
            Debug.Log("[Undertow] 16 campaign routes passed including checkpoint serialization.");
        }

        // before HDRP's own build preprocessor (int.MinValue + 100)
        public int callbackOrder => int.MinValue + 10;

        public void OnPreprocessBuild(BuildReport report)
        {
            int added = 0;
            try
            {
                added = UndertowProjectSetup.EnsureAlwaysIncludedShaders();
            }
            catch (System.Exception ex)
            {
                // GraphicsSettings.asset already lists them; this is the safety net, not a reason to stop the build
                Debug.LogWarning("[Undertow] could not check Always Included Shaders: " + ex.Message);
            }
            try
            {
                // the HDRP asset in the repository is a bare file: the options the game relies on (render scale,
                // unused features switched off) are written here so that a cloud build has them too
                UndertowProjectSetup.EnsurePipeline();
                UndertowProjectSetup.EnsurePlayerSettings();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Undertow] could not configure the HDRP asset: " + ex.Message + " (the game still runs; render scale will not be active)");
            }
            int mats = UndertowProjectSetup.BakeMaterials();
            if (mats < MatLib.Defs.Length)
                throw new BuildFailedException("[Undertow] material bake failed (" + mats + "/" + MatLib.Defs.Length +
                    "): HDRP/Lit or HDRP/Unlit was not found. A player built now would render magenta.");
            AssetDatabase.SaveAssets();
            CampaignPreflight();
            Debug.Log("[Undertow] build preprocess: " + mats + " materials baked into Resources, " + added + " shader(s) added to Always Included Shaders.");
        }
    }
}
#endif
