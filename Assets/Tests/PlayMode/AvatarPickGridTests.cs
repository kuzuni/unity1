using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T551 — **아바타 고르기 격자**(정본 `style.css` 3061~3064 `.avatar-pick-btn`)의 틀을 붙들어 두는 자.
    ///
    /// 까닭: T33 98회차가 묶음 ③ 의 **가장 큰 자리**(칸 24개 · 고리 24개)를 고쳤는데 — 칸마다 `PopupKit.Avatar`
    /// 를 불러 **테를 한 겹 더**(80% 짜리 `line`+`face`) 그리고 초상을 20% 줄이던 것을 걷어 «흰 면 + ol2 테 +
    /// 그 안을 꽉 채우는 초상» 한 겹으로 되돌렸다 — 그 칸을 **어느 샷도 담지 않고 어느 자도 안 센다**:
    /// 격자는 `ProfilePopup.cs` 의 `picking` 일 때만 서고 그 상태는 **연필(`avatar-edit`)을 눌러야** 오는데,
    /// `UiShotsTests` 의 `profile` 자리는 팝업을 열기만 한다(74장에 0). 그래서 되돌아가도 아무도 안 운다
    /// (T546·T549·T534 와 같은 갈래 — 자리가 틀린 것이 아니라 **그 상태를 촬영이 안 만든다**).
    ///
    /// 이 자는 **게임 코드를 안 고친다** — 98회차의 고침을 **두 수**로 못박는다:
    ///   ⓐ 칸 안의 틀이 **한 겹**이다(칸 밑에 또 `line`+`face` 짝을 가진 상자가 0 — 되돌아오면 24개가 생긴다).
    ///   ⓑ 초상(`portrait`)이 흰 면(`face`)을 **꽉 채운다**(80% 가 아니다) · 그 면이 **자르개**다(`Mask`).
    /// 그리고 §1 «실제 화면을 본다» 몫으로 진단 샷 `screen_t551-avatar-pick` 한 장을 굽는다 —
    /// 원작 `shot-screens.js` 의 `SCREENS` 에 그 상태가 없으니 **채점 짝 목록에는 안 넣는다**(점수가 안 움직인다).
    /// ⚠ 등재문 ⓑ 의 «키라인 고리가 **한 바퀴 돈다**»(번지기 잣대 · 8이음)는 이 회차에 **안 넣었다** —
    ///   99회차가 쓴 그 자는 재사용 가능한 자가 아니라 **그 회차의 손 셈**이었다. 샷을 먼저 남겨 다음 회차가
    ///   그 잣대를 **이 샷 위에서** 돌릴 수 있게 한다(남은 몫 · 거짓 초록을 만들지 않는다).
    /// </summary>
    public class AvatarPickGridTests
    {
        private static void DeleteSave()
        {
            try { if (System.IO.File.Exists(SaveIo.SavePath)) System.IO.File.Delete(SaveIo.SavePath); } catch (System.Exception) { }
        }

        private static IEnumerator Boot()
        {
            DeleteSave();
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(MetaHost.Ready && PopupLayer.Instance != null && Hud.Instance != null) && t < 30f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(MetaHost.Ready, "MetaHost 가 30초 안에 서지 않았다");
            Assert.IsNotNull(PopupLayer.Instance, "팝업 층이 서지 않았다");
            yield return null;
        }

        static bool NoGraphics()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        }

        /// <summary>프로필을 열고 연필(`avatar-edit`)을 눌러 격자를 세운다 — 그 팝업을 돌려준다.</summary>
        private static IEnumerator OpenPickGrid()
        {
            MetaHost h = MetaHost.Instance;
            ProfilePopup.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup p = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(p, "프로필 팝업");
            Button avEdit = null;
            foreach (Button b in p.Root.GetComponentsInChildren<Button>(true)) if (b.name == "avatar-edit") avEdit = b;
            Assert.IsNotNull(avEdit, "아바타 연필 버튼(avatar-edit)을 못 찾았다 — 이 상태가 안 서면 격자도 없다");
            avEdit.onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        /// <summary>격자 칸(`av-0`·`av-1` …) 목록 — 선 자리만.</summary>
        private static System.Collections.Generic.List<RectTransform> Cells()
        {
            Popup p = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(p, "프로필 팝업(연필 뒤)");
            var cells = new System.Collections.Generic.List<RectTransform>();
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (!rt.name.StartsWith("av-")) continue;
                int idx;
                if (!int.TryParse(rt.name.Substring(3), out idx)) continue;   // `avatar-edit` 꼴은 뺀다
                cells.Add(rt);
            }
            return cells;
        }

        /// <summary>
        /// T551 ⓐ — 칸마다 틀이 **한 겹**이다. 98회차가 걷은 `PopupKit.Avatar` 는 칸 밑에 **또 하나의**
        /// `line`+`face` 짝(80% 크기)을 만들었다 — 그 짝이 **하나도** 없어야 한다(되돌아오면 24개가 생긴다).
        /// </summary>
        [UnityTest]
        public IEnumerator 아바타_고르기_칸의_틀은_한_겹이다()
        {
            yield return Boot();
            yield return OpenPickGrid();
            string[] pool = MetaHost.Instance.Meta.Avatars.Pool;
            var cells = Cells();
            Assert.AreEqual(pool.Length, cells.Count,
                "고르기 칸 수가 아바타 표(Meta.Avatars.Pool)와 다르다 — 격자가 안 섰거나 이름이 바뀌었다");
            Assert.Greater(cells.Count, 1, "칸이 하나도 없다 — 연필을 눌러도 격자가 안 섰다");
            int nested = 0;
            foreach (RectTransform cell in cells)
            {
                Transform line = cell.Find("line"), face = cell.Find("face");
                Assert.IsNotNull(line, cell.name + ": 고리(line)가 없다 — 정본 3061 `.avatar-pick-btn { border: var(--ol2) … }`");
                Assert.IsNotNull(face, cell.name + ": 흰 면(face)이 없다 — 정본 3062");
                // 칸 **밑**에 또 `line`+`face` 짝이 있으면 그것이 걷어낸 그 틀이다(칸 안에 칸).
                foreach (RectTransform rt in cell.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rt == cell) continue;
                    if (rt.Find("line") != null && rt.Find("face") != null) nested++;
                }
            }
            Assert.AreEqual(0, nested,
                "칸 안에 또 `line`+`face` 틀이 " + nested + "겹 있다 — `PopupKit.Avatar` 가 그 자리에 돌아왔다"
                + "(정본 3064 `.avatar-pick-btn` 은 **틀이 하나**다 · T33 98회차)");
            MetaHost.Instance.Popups.Hide(ProfilePopup.Name);
            yield return null;
        }

        /// <summary>
        /// T551 ⓑ — 초상이 흰 면을 **꽉 채운다**. 정본 7222 `.ico.av-ico { width: 100%; height: 100% }` —
        /// 걷어낸 틀은 초상을 **80%** 로 줄여 칸 안에 빈 테가 한 겹 더 보였다. 면이 **자르개**(`Mask`)라
        /// 초상의 모서리가 틀과 같은 반경으로 잘린다(정본 3064 의 `overflow: hidden`).
        /// </summary>
        [UnityTest]
        public IEnumerator 아바타_고르기_칸의_초상은_면을_꽉_채우고_그_면이_자르개다()
        {
            yield return Boot();
            yield return OpenPickGrid();
            var cells = Cells();
            Assert.Greater(cells.Count, 1, "칸이 하나도 없다");
            int seen = 0;
            foreach (RectTransform cell in cells)
            {
                RectTransform face = cell.Find("face") as RectTransform;
                Assert.IsNotNull(face, cell.name + ": 흰 면(face)");
                RectTransform portrait = face.Find("portrait") as RectTransform;
                if (portrait == null) continue;                    // 아틀라스에 없는 아바타는 초상이 없다(빈 흰 타일)
                seen++;
                Assert.AreEqual(face.rect.width, portrait.rect.width, 0.01f,
                    cell.name + ": 초상 폭이 면과 다르다 — 정본 7222 는 `width: 100%` 다(걷어낸 틀은 80% 였다)");
                Assert.AreEqual(face.rect.height, portrait.rect.height, 0.01f,
                    cell.name + ": 초상 높이가 면과 다르다 — 정본 7222 는 `height: 100%` 다");
                Assert.IsNotNull(face.GetComponent<Mask>(),
                    cell.name + ": 면이 자르개가 아니다 — 정본 3064 `overflow: hidden` 이 초상 모서리를 자른다");
            }
            Assert.Greater(seen, 1, "초상이 걸린 칸이 하나도 없다 — 아틀라스가 비었나");
            MetaHost.Instance.Popups.Hide(ProfilePopup.Name);
            yield return null;
        }

        /// <summary>
        /// T551 — §1 몫의 **진단 샷** 한 장(`screen_t551-avatar-pick`). 그 상태는 원작 촬영 목록에 없으니
        /// **채점 짝 목록에도 안 넣는다**(점수는 안 움직인다 · T549 가 쓴 길). 그림이 남으면 다음 회차가
        /// 99회차의 «키라인 고리가 한 바퀴 돈다» 번지기 잣대를 **이 샷 위에서** 돌릴 수 있다.
        /// </summary>
        [UnityTest]
        public IEnumerator 아바타_고르기_격자_진단_샷을_한_장_남긴다()
        {
            yield return Boot();
            yield return OpenPickGrid();
            var cells = Cells();
            Assert.Greater(cells.Count, 1, "칸이 하나도 없다 — 찍을 것이 없다");
            if (NoGraphics()) Assert.Ignore("그래픽 장치가 없다 — 그림은 CI 의 유니티 잡이 굽는다");
            PlayShot.Capture("screen_t551-avatar-pick");
            MetaHost.Instance.Popups.Hide(ProfilePopup.Name);
            yield return null;
        }
    }
}
