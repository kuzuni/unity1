using System.Collections;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Core.Meta;
using Forge.Core.Save;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T549 1회차 — **퀘스트 시트를 촬영에 들인다**.
    ///
    /// T33 97회차가 런 1461 의 촬영 73장을 전수로 훑어, 표가 쥔 막대 채움 색 셋 중 `quest_bar`(**#4fc3f7**)와
    /// `quest_bar_done`(**#81e884**)이 **어느 화면에도 안 나온다**는 것을 봤다. 까닭은 단순하다 — **퀘스트 시트를 아무 샷도 열지 않는다**.
    /// 값은 `SurfaceArtTests`·`PinnedColorSitesTests` 가 이미 지키는데 **그림은 아무도 안 봤다**.
    ///
    /// **채점 화면이 아니라 진단 샷으로 들인다** — 정본 `web/tools/shot-screens.js` 의 `SCREENS` 스물여덟 줄에
    /// 퀘스트 화면이 **없고**(`quest` 라는 낱말이 그 파일에 한 번도 안 나온다) 원작 샷 서른 장에도 짝이 없다.
    /// 짝이 없는 화면을 `UiShotsTests` 의 표에 넣으면 채점 기준선만 한 번 튀고 **견줄 원작이 없어** 점수가 뜻을 못 가진다(T549 판정 ⓑ).
    ///
    /// **두 상태를 한 화면에 세운다** — 퀘스트 막대는 **색이 상태 신호**다(정본 8805 `.qst-bar i { background: #4fc3f7 }` ·
    /// 8806 `.qst-row.done .qst-bar i { background: #81e884 }`). 그래서 한 줄은 **수령 대기**(done = 초록)로, 다른 줄은
    /// **진행 중**(부분 채움 = 파랑)으로 세워야 «본 것» 이 된다. 트랙(`quest_bar_bg` **#262c34** · 정본 7991)도 같이 센다.
    /// </summary>
    public class QuestBarShotTests
    {
        /// <summary>97회차가 쓴 잣대 — 그 색이 «화면에 있다» 고 말할 최소 화소 수.</summary>
        const int MinPixels = 20;

        private static IEnumerator Boot()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(MetaHost.Ready && PopupLayer.Instance != null) && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(MetaHost.Ready, "MetaHost 가 20초 안에 준비되지 않았다");
            yield return null;
        }

        [TearDown]
        public void CleanSave()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
        }

        static bool NoGraphics()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        }

        /// <summary>진행도만 손으로 세운다 — 첫 줄은 수령 대기(꽉) · 둘째 줄은 진행 중(45%) · 나머지는 0 그대로.</summary>
        static void Stage(MetaHost h, out double donePct, out double progPct)
        {
            List<Quest> list = h.Quests.List(h.QuestState);
            Assert.GreaterOrEqual(list.Count, 2, "퀘스트가 둘 이상이어야 두 상태를 한 화면에 세운다");
            list[0].Prog = list[0].Need;              // 수령 대기 = 초록 채움 100%
            list[1].Prog = list[1].Need * 0.45;       // 진행 중 = 파랑 채움 45%
            donePct = 1.0;
            progPct = 0.45;
            Assert.IsTrue(h.Quests.IsDone(list[0]), "첫 줄은 수령 대기여야 한다");
            Assert.IsFalse(h.Quests.IsDone(list[1]), "둘째 줄은 진행 중이어야 한다");
            Assert.GreaterOrEqual(h.Quests.ReadyCount(h.QuestState), 1, "일괄수령이 살아 있어야 그 화면이 «수령 대기» 상태다");
        }

        /// <summary>
        /// 막대 색 셋이 **상자 수로** 서 있는가 — 그래픽 장치가 없어도 도는 자다(채움 색 키와 비가 맞는지 본다).
        /// 화소는 아래 자가 본다.
        /// </summary>
        [UnityTest]
        public IEnumerator 퀘스트_줄_둘이_수령대기_초록과_진행중_파랑으로_선다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            double donePct, progPct;
            Stage(h, out donePct, out progPct);
            QuestSheet.Open(h);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;

            Popup p = h.Popups.Find(QuestSheet.Name);
            Assert.IsNotNull(p, "퀘스트 시트가 열려 있다");
            List<Quest> list = h.Quests.List(h.QuestState);

            Image doneFill = FillOf(p.Root, list[0].Id);
            Image progFill = FillOf(p.Root, list[1].Id);
            Assert.IsNotNull(doneFill, "수령 대기 줄의 채움");
            Assert.IsNotNull(progFill, "진행 중 줄의 채움");
            Assert.AreEqual((Color32)UiKit.C("quest_bar_done"), (Color32)doneFill.color, "수령 대기 채움 = 표 quest_bar_done(정본 8806 #81e884)");
            Assert.AreEqual((Color32)UiKit.C("quest_bar"), (Color32)progFill.color, "진행 중 채움 = 표 quest_bar(정본 8805 #4fc3f7)");
            Assert.AreEqual(1f, doneFill.rectTransform.anchorMax.x, 1e-3f, "수령 대기는 꽉 찬다");
            Assert.AreEqual((float)progPct, progFill.rectTransform.anchorMax.x, 0.02f, "진행 중은 45% 쯤 찬다");
            Assert.Greater(progFill.rectTransform.anchorMax.x, 0.2f, "부분 채움이 보이게 선다");
            Assert.Less(progFill.rectTransform.anchorMax.x, 0.8f, "부분 채움이 보이게 선다");
            h.Popups.Hide(QuestSheet.Name);
            yield return null;
        }

        /// <summary>
        /// **화면에 그 색이 있는가** — 97회차가 73장에서 못 찾은 세 색을 한 장에서 센다. §1 몫으로 진단 샷
        /// `screen_t549-quest` 를 같이 굽는다(채점 짝 목록에는 없는 이름이라 점수는 안 움직인다).
        /// </summary>
        [UnityTest]
        public IEnumerator 퀘스트_막대_색_셋이_한_화면에_실제로_칠해진다()
        {
            yield return Boot();
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 화소는 CI 의 유니티 잡이 본다");
            MetaHost h = MetaHost.Instance;
            double donePct, progPct;
            Stage(h, out donePct, out progPct);
            QuestSheet.Open(h);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;

            Assert.IsNotNull(h.Popups.Find(QuestSheet.Name), "퀘스트 시트가 열려 있다");
            PlayShot.Capture("screen_t549-quest");

            string[] keys = { "quest_bar", "quest_bar_done", "quest_bar_bg" };
            int[] got = CountColors(keys);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < keys.Length; i++)
            {
                Color32 c = UiKit.C(keys[i]);
                sb.Append(keys[i]).Append(" rgb ").Append(c.r).Append(',').Append(c.g).Append(',').Append(c.b)
                  .Append(" = ").Append(got[i]).Append("화소 ");
            }
            Debug.Log("[T549] " + sb.ToString());
            for (int i = 0; i < keys.Length; i++)
                Assert.Greater(got[i], MinPixels, "표 " + keys[i] + " 색이 화면에 " + MinPixels + "화소도 없다(97회차의 잣대) — " + sb.ToString());
        }

        static Image FillOf(Transform root, string questId)
        {
            foreach (RectTransform rt in root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "q-" + questId)
                {
                    Transform f = rt.Find("row/bar/face/fill");
                    return f == null ? null : f.GetComponent<Image>();
                }
            return null;
        }

        /// <summary>
        /// UI 한 장을 그려 **색마다** 맞는 화소 수를 센다(±2 바이트 — 유니티가 1~2 어긋나게 그리는 자리를 T517 이 실측했다).
        /// 길은 T87 `ForgeUiTests.CountPixels`·T546 `ForgeBarFillTests.ColumnProfile` 과 같다(재는 카메라는 URP 후처리를 끈다 — 결정 564).
        /// </summary>
        static int[] CountColors(string[] keys)
        {
            UiRoot root = UiRoot.Instance;
            Canvas canvas = root.Canvas;
            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevActive = RenderTexture.active;
            int w = Mathf.Max(64, Screen.width), ht = Mathf.Max(64, Screen.height);
            RenderTexture rt = new RenderTexture(w, ht, 24, RenderTextureFormat.ARGB32);
            GameObject camGo = new GameObject("t549-pixel-cam");
            Camera cam = camGo.AddComponent<Camera>();
            Texture2D shot = null;
            int[] out_ = new int[keys.Length];
            try
            {
                if (Camera.main != null) cam.CopyFrom(Camera.main);
                ShotCam.CopyUrp(Camera.main, cam).renderPostProcessing = false;
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.targetTexture = rt;
                cam.ResetProjectionMatrix();
                cam.cullingMask = 1 << canvas.gameObject.layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                root.Layout();
                Canvas.ForceUpdateCanvases();
                cam.Render();

                RenderTexture.active = rt;
                shot = new Texture2D(w, ht, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0f, 0f, w, ht), 0, 0);
                shot.Apply(false);

                Color32[] want = new Color32[keys.Length];
                for (int i = 0; i < keys.Length; i++) want[i] = UiKit.C(keys[i]);
                Color32[] px = shot.GetPixels32();
                for (int k = 0; k < px.Length; k++)
                {
                    Color32 c = px[k];
                    for (int i = 0; i < want.Length; i++)
                        if (Mathf.Abs(c.r - want[i].r) <= 2 && Mathf.Abs(c.g - want[i].g) <= 2 && Mathf.Abs(c.b - want[i].b) <= 2) out_[i]++;
                }
                return out_;
            }
            finally
            {
                RenderTexture.active = prevActive;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                root.Layout();
                cam.targetTexture = null;
                if (shot != null) Object.Destroy(shot);
                Object.Destroy(camGo);
                Object.Destroy(rt);
            }
        }
    }
}
