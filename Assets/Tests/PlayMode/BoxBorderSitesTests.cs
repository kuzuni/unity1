using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Forge.Core.Forging;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T365 4회차 — 정본 `border` 폭 단이 ol2 인 자리 여섯이 클론에서 `line2_px`(4) 로 선다(전엔 ol1 = `line_px` 2 · 둥근 버튼은 ol3 = 6).
    /// 클론의 테는 «바깥 고리 + 안쪽 면 r − 폭» 두 장이고 안쪽 면은 <c>PopupKit.Inset(face, 폭)</c> 으로 앉으므로 **안쪽 면의 offset** 이 곧 폭이다.
    /// 프로필 팝업: 칸(`.profile-field` 3047) · 아바타 고르기(`.avatar-pick-btn` 3061) · 설정 행 버튼(`.settings-act` 3121) — 채팅 화면: 입력줄 위 테(3444) · 입력칸(3450) · 둥근 버튼(3284 ol2 를 3289 `border-width` 가 ol1 로 덮는다 · T469).
    /// 6회차: 리그 행(`.league-row` 2328) · 리그 보상 표(`.league-reward-table` 2537) · 플레이어 정보 폴백 미리보기(`.pinfo-preview` 3185).
    /// </summary>
    public class BoxBorderSitesTests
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

        /// <summary>«line» 고리와 «face» 안쪽 면을 둘 다 가진 상자 — 안쪽 면 offset(= Inset 폭)을 돌려준다.</summary>
        private static float RingWidth(Transform box, string what)
        {
            Transform line = box.Find("line"), face = box.Find("face");
            Assert.IsNotNull(line, what + ": 고리(line)가 없다");
            Assert.IsNotNull(face, what + ": 안쪽 면(face)이 없다");
            RectTransform frt = (RectTransform)face;
            Assert.AreEqual(frt.offsetMin.x, -frt.offsetMax.x, 0.01f, what + ": 안쪽 면은 좌우 같은 만큼 들어간다");
            return frt.offsetMin.x;
        }

        /// <summary>
        /// T365 15회차 — 메인 화면의 남은 넷. 정본은 **같은 화면에서도 단이 섞인다**:
        /// 상단바 카드(92)는 ol1 인데 그 안의 아바타(100)는 **ol2** · 웨이브 핍(189)과 트랙(185)도 **ol2** ·
        /// 채팅 띠 위 줄은 3229 의 ol1 을 **3639 가 ol2 로 덮는다**(뒤 규칙이 이긴다).
        /// 클론은 넷 다 `line_px`(ol1) 한 값으로 그려 한 단 얇았다.
        /// </summary>
        /// <summary>
        /// T365 20회차 — 모루 «보류» 배지의 테. 정본 1000 `.anvil-btn.held-slot .held-tag { border: var(--ol2) solid #000 }`
        /// 인데 클론은 `PopupKit.Line`(ol1)이라 한 단 얇았다. 이 자리는 배지가 «면 먼저 · 고리 나중 + 따로 `Inset`» 꼴이라
        /// `check_box_borders` 의 짝 탐지가 안 잡는다 — 그래서 여기서 직접 잰다(고리와 면의 크기 차로 폭을 읽는다).
        /// </summary>
        [UnityTest]
        public IEnumerator 모루_보류_배지의_테는_정본_ol2_다()
        {
            yield return Boot();
            ForgeHost h = ForgeHost.Instance;
            h.SetPendingCraft(h.Engine.RollItem());
            ForgeSheet.Render(h);
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform tagBox = null;
            foreach (RectTransform rt in UiRoot.Instance.Sheet.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "held-tag-bg") { tagBox = rt; break; }
            Assert.IsNotNull(tagBox, "보류 배지 상자(held-tag-bg)가 없다 — 대기품이 서야 나온다");
            RectTransform ring = (RectTransform)tagBox.Find("ring"), face = (RectTransform)tagBox.Find("bg");
            Assert.IsNotNull(ring, "배지 고리(ring)"); Assert.IsNotNull(face, "배지 면(bg)");
            Assert.AreEqual(face.offsetMin.x, -face.offsetMax.x, 0.01f, "배지 면은 좌우 같은 만큼 들어간다");
            Assert.AreEqual(UiKit.L("line2_px"), face.offsetMin.x, 0.01f,
                "정본 1000 `.held-tag { border: var(--ol2) solid #000 }` — 전엔 ol1 이라 한 단 얇았다");
        }

        /// <summary>
        /// T365 19회차 — 자동 제련 팝업의 검은 두 자리. 정본 4785 `.af-spinner` · 4793 `.af-dd-list` 는 둘 다
        /// **면 `#17181a` + `var(--ol3) solid var(--pp-line)` 테** 인데, 클론은 `pp_line`(#000000) 판 **한 장**이라
        /// 테가 아예 없었고 면까지 순검정이었다(`pp_ink` 가 곧 정본의 #17181a).
        /// 이 자리는 `check_box_borders` 로는 **못 가른다** — 둘 다 `ForgeAutoPopup.Render` 한 몸통 안이고
        /// 그 몸통엔 ol3 테가 여럿이라 판정이 옆자리 덕인지 갈리지 않는다. 그래서 여기서 직접 잰다.
        /// </summary>
        [UnityTest]
        public IEnumerator 자동_제련_스피너와_드롭다운은_순검정_판이_아니라_면_더하기_ol3_테다()
        {
            yield return Boot();
            ForgeHost fh = ForgeHost.Instance;
            fh.S.BestChapter = 3; fh.S.BestStage = 1; fh.Pull();
            ForgeAutoPopup.Open(fh);
            yield return null;
            ForgeAutoPopup.ToggleDropdown(fh);   // 드롭다운은 열려 있을 때만 선다
            yield return null;
            Canvas.ForceUpdateCanvases();

            Popup p = fh.Meta.Popups.Find(ForgeAutoPopup.Name);
            Assert.IsNotNull(p, "자동 제련 팝업이 열려 있다");
            float ol3 = UiKit.L("line3_px");
            Color ink = UiKit.C("pp_ink"), line = UiKit.C("pp_line");

            foreach (string what in new[] { "af-spinner", "af-dd-list" })
            {
                RectTransform box = null;
                foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                    if (rt.name == what) { box = rt; break; }
                Assert.IsNotNull(box, what + " 를 못 찾았다");
                // `RadiusUi.Outlined` 는 상자(face 또는 bg) 밑에 테 «line» 과 안쪽 면 «face» 를 둔다
                Transform pair = box.Find("face") ?? box.Find("bg");
                Assert.IsNotNull(pair, what + ": 테·면 상자");
                Assert.AreEqual(ol3, RingWidth(pair, what), 0.01f,
                    what + ": 정본은 ol3 테다(전엔 테가 아예 없었다)");
                Image face = pair.Find("face").GetComponent<Image>();
                Image ring = pair.Find("line").GetComponent<Image>();
                Assert.AreEqual(ink.r, face.color.r, 1f / 255f, what + ": 면은 정본 #17181a(pp_ink)다 — 순검정이 아니다");
                Assert.AreEqual(ink.g, face.color.g, 1f / 255f, what + ": 면 G");
                Assert.AreEqual(ink.b, face.color.b, 1f / 255f, what + ": 면 B");
                Assert.AreEqual(line.r, ring.color.r, 1f / 255f, what + ": 테는 --pp-line(순검정)이다");
                Assert.Greater(Mathf.Abs(face.color.r - ring.color.r) + Mathf.Abs(face.color.g - ring.color.g) + Mathf.Abs(face.color.b - ring.color.b), 1f / 255f,
                    what + ": 면과 테가 같은 색이면 두 겹을 세운 뜻이 없다");
            }
        }

        [UnityTest]
        public IEnumerator 상단바_아바타와_웨이브_핍_트랙과_채팅_띠는_카드와_달리_정본_ol2_다()
        {
            yield return Boot();
            Canvas.ForceUpdateCanvases();
            float ol1 = UiKit.L("line_px"), ol2 = UiKit.L("line2_px");
            Assert.Greater(ol2, ol1, "ol2 는 ol1 보다 두껍다 — 아니면 이 자는 아무것도 못 가른다");

            // 상단바: 카드는 ol1(정본 92) · 그 안 아바타는 ol2(정본 100)
            GameObject card = GameObject.Find("profile-card");
            Assert.IsNotNull(card, "프로필 카드");
            // ⚠ 이 자리는 «고리 상자 + line/face 자식» 꼴이 아니다 — 상자 «avatar» **자체가 고리**고 그 안에 면 하나다
            //   (`Hud.Build`: `UiKit.Rounded(card, "avatar", "pp_line", …)` + `UiKit.Rounded(avRing.transform, "face", …)`).
            //   그래서 `RingWidth`(line+face 를 찾는다)로는 못 잰다 — 런 940 이 그렇게 빨갰다(16회차 수리).
            Transform avatar = card.transform.Find("avatar");
            Assert.IsNotNull(avatar, "카드 안 아바타 타일");
            RectTransform avFace = (RectTransform)avatar.Find("face");
            Assert.IsNotNull(avFace, "아바타 안쪽 면(face)");
            Assert.AreEqual(avFace.offsetMin.x, -avFace.offsetMax.x, 0.01f, "아바타 면은 좌우 같은 만큼 들어간다");
            Assert.AreEqual(ol2, avFace.offsetMin.x, 0.01f,
                "정본 100 `.profile-card .avatar { border: var(--ol2) solid #000 }`");

            // 웨이브 핍: 고리 두께 = (고리 크기 − 면 크기) / 2
            Hud.Instance.SetWaves(5, 2, -1);
            yield return null;
            GameObject row = GameObject.Find("wave-pips");
            Assert.IsNotNull(row, "웨이브 노드 줄");
            RectTransform ring = (RectTransform)row.transform.Find("pip-1/ring");
            RectTransform fill = (RectTransform)row.transform.Find("pip-1/fill");
            Assert.IsNotNull(ring, "핍 고리"); Assert.IsNotNull(fill, "핍 면");
            Assert.AreEqual(ol2, (ring.sizeDelta.x - fill.sizeDelta.x) * 0.5f, 0.01f,
                "정본 189 `.pip { border: var(--ol2) solid var(--pp-line) }`");

            // 트랙: 흰 심(core)이 검정 판(edge) 안으로 들어간 만큼이 위·아래 두 줄의 두께다
            RectTransform core = (RectTransform)row.transform.Find("track/core");
            Assert.IsNotNull(core, "트랙 심(core)");
            Assert.AreEqual(ol2, core.offsetMin.y, 0.01f,
                "정본 185 `#wave-pips::before { border-top/bottom: var(--ol2) … }`");

            // 채팅 띠 위 줄
            Transform chatLine = UiRoot.Instance.Chat.Find("line");
            Assert.IsNotNull(chatLine, "채팅 띠 위 줄");
            Assert.AreEqual(ol2, ((RectTransform)chatLine).sizeDelta.y, 0.01f,
                "정본 3639 `#chat-preview { border-top: var(--ol2) … }` 가 3229 의 ol1 을 덮는다");
        }

        [UnityTest]
        public IEnumerator 프로필_칸_아바타_고르기_설정_버튼의_테는_정본_ol2_다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            float ol2 = UiKit.L("line2_px"), ol1 = UiKit.L("line_px");
            Assert.Greater(ol2, ol1, "line2_px 는 line_px 보다 두껍다(4 > 2)");
            ProfilePopup.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup p = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(p, "프로필 팝업");
            int fields = 0, picks = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.Find("line") == null || rt.Find("face") == null) continue;
                if (rt.Find("text") != null || rt.Find("ico") != null) { fields++; Assert.AreEqual(ol2, RingWidth(rt, "프로필 칸 " + rt.name), 0.01f); }
            }
            Assert.Greater(fields, 0, "프로필 칸(.profile-field)을 못 찾았다");
            // 아바타 고르기 격자(.avatar-pick-btn)는 연필(avatar-edit)을 눌러야 펼쳐진다(정본 profile.js picking 토글)
            Button avEdit = null;
            foreach (Button b in p.Root.GetComponentsInChildren<Button>(true)) if (b.name == "avatar-edit") avEdit = b;
            Assert.IsNotNull(avEdit, "아바타 연필 버튼(avatar-edit)을 못 찾았다");
            avEdit.onClick.Invoke();
            yield return null;
            Canvas.ForceUpdateCanvases();
            p = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(p, "프로필 팝업(연필 뒤)");
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.Find("line") == null || rt.Find("face") == null) continue;
                if (rt.name.StartsWith("av-", System.StringComparison.Ordinal)) { picks++; Assert.AreEqual(ol2, RingWidth(rt, "아바타 고르기 " + rt.name), 0.01f); }
            }
            Assert.Greater(picks, 0, "아바타 고르기 칸(.avatar-pick-btn)을 못 찾았다");
            // 설정 화면의 행 버튼(.settings-act)
            ProfilePopup.Close(h);
            yield return null;
            ProfilePopup.Open(h);
            yield return null;
            ProfilePopup.SwitchView(h, "settings");
            yield return null;
            Canvas.ForceUpdateCanvases();
            p = PopupLayer.Instance.Find(ProfilePopup.Name);
            int acts = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "act" && rt.Find("line") != null && rt.Find("face") != null) { acts++; Assert.AreEqual(ol2, RingWidth(rt, "설정 행 버튼"), 0.01f); }
            Assert.Greater(acts, 0, "설정 행 버튼(.settings-act)을 못 찾았다");
            ProfilePopup.Close(h);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 채팅_입력줄의_위_테_입력칸은_정본_ol2_고_둥근_버튼은_border_width_가_덮은_ol1_다()
        {
            yield return Boot();
            float ol2 = UiKit.L("line2_px");
            float ol1 = UiKit.L("line_px");   // T469 — 정본 3284 `border: var(--ol2)` 를 같은 블록 3289 `border-width: var(--ol1)` 이 덮는다(주석 «테두리도 2px 이 아니라 1px»)
            Assert.Less(ol1, ol2, "ol1 < ol2");
            Hud.Instance.ChatButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(PopupLayer.Instance.IsOpen(ChatScreen.Name), "채팅 줄 → 전체화면 채팅");
            Canvas.ForceUpdateCanvases();
            Popup p = PopupLayer.Instance.Find(ChatScreen.Name);
            Transform bar = null, close = null, input = null;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name == "close" && rt.Find("line") != null) close = rt;
                else if (rt.name == "input" && rt.Find("line") != null) input = rt;
                else if (rt.name == "line" && rt.parent != null && rt.parent.Find("bg") != null && rt.parent.Find("close") != null) bar = rt;
            }
            Assert.IsNotNull(bar, "입력줄 위 테(line)를 못 찾았다");
            Assert.IsNotNull(close, "둥근 버튼(close)을 못 찾았다");
            Assert.IsNotNull(input, "입력칸(input)을 못 찾았다");
            Assert.AreEqual(ol2, ((RectTransform)bar).rect.height, 0.01f, "입력줄 위 테 = ol2(정본 3444)");
            Assert.AreEqual(ol1, RingWidth(close, "둥근 버튼"), 0.01f, "둥근 뒤로 버튼 = ol1(정본 3289 border-width 가 3284 의 ol2 를 덮는다 · T469)");
            Assert.AreEqual(ol2, RingWidth(input, "입력칸"), 0.01f);
            yield return null;
        }
        [UnityTest]
        public IEnumerator 리그_행과_보상_표의_테는_정본_ol2_다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            float ol2 = UiKit.L("line2_px");
            LeagueSheet.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup p = PopupLayer.Instance.Find(LeagueSheet.Name);
            Assert.IsNotNull(p, "리그 시트");
            // 행의 테는 `PopupKit.Outlined(row, "face", …)` — 행 아래 «face» 상자가 고리(line)·안쪽 면(face)을 품는다(7회차 수리 · 6회차 자는 행 바로 아래에서 찾아 0).
            // 이름을 «face» 로 못 박는다 — 행 안의 아바타(`PopupKit.Avatar`)도 line+face 를 품는데 그 고리는 ol1 이고 자 KNOWN(`.league-avatar` · Popups.cs T331 lock)의 몫이다(8회차 수리 · 런 688 이 2.0 을 봤다).
            int rows = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "face" && rt.parent != null && rt.parent.name.StartsWith("row-", System.StringComparison.Ordinal) && rt.Find("line") != null && rt.Find("face") != null) { rows++; Assert.AreEqual(ol2, RingWidth(rt, "리그 행 " + rt.parent.name), 0.01f); }
            Assert.Greater(rows, 0, "리그 행(.league-row)을 못 찾았다");
            h.Popups.Hide(LeagueSheet.Name);
            yield return null;
            LeagueSheet.OpenRewards(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            p = PopupLayer.Instance.Find(LeagueSheet.RewardsName);
            Assert.IsNotNull(p, "리그 보상");
            Transform table = null;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "face" && rt.parent != null && rt.parent.name == "table" && rt.Find("line") != null && rt.Find("face") != null) table = rt;
            Assert.IsNotNull(table, "보상 표(.league-reward-table)를 못 찾았다");
            Assert.AreEqual(ol2, RingWidth(table, "보상 표"), 0.01f);
            h.Popups.Hide(LeagueSheet.RewardsName);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 플레이어_정보_폴백_미리보기의_테는_정본_ol2_다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            float ol2 = UiKit.L("line2_px");
            // 미니 씬이 서면 폴백이 안 그려지므로(정본도 같다) 이 자에서만 미니 씬 시작을 떼어 폴백을 강제한다
            var saved = PlayerInfoPopup.PreviewStart;
            PlayerInfoPopup.PreviewStart = null;
            try
            {
                PlayerInfoPopup.Open(h);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Popup p = PopupLayer.Instance.Find(PlayerInfoPopup.Name);
                Assert.IsNotNull(p, "플레이어 정보");
                Transform preview = null;
                foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                    if (rt.name == "preview" && rt.Find("line") != null && rt.Find("face") != null) preview = rt;
                Assert.IsNotNull(preview, "폴백 미리보기(.pinfo-preview)를 못 찾았다");
                Assert.AreEqual(ol2, RingWidth(preview, "폴백 미리보기"), 0.01f);
                h.Popups.Hide(PlayerInfoPopup.Name);
                yield return null;
            }
            finally { PlayerInfoPopup.PreviewStart = saved; }
        }
        /// <summary>T365 10회차 — T331 범위 축소로 열린 자리: 설정 토글(정본 3108 ol2) · 프로필 큰 아바타(3002 ol3) · 리그 행 아바타(작은 아바타 ol2) · 퀘스트 막대(2040 ol2 · 전엔 테 없음).</summary>
        [UnityTest]
        public IEnumerator 설정_토글과_아바타_둘과_퀘스트_막대의_테는_정본_단이다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            float ol2 = UiKit.L("line2_px"), ol3 = UiKit.L("line3_px");
            ProfilePopup.Open(h);
            yield return null;
            Popup p = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(p, "프로필");
            Transform big = null;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "avatar" && rt.Find("line") != null && rt.Find("face") != null) { big = rt; break; }
            Assert.IsNotNull(big, "프로필 큰 아바타(.profile-avatar-big)");
            Assert.AreEqual(ol3, RingWidth(big, "큰 아바타"), 0.01f);
            ProfilePopup.SwitchView(h, "settings");
            yield return null;
            p = PopupLayer.Instance.Find(ProfilePopup.Name);
            int toggles = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.Find("knob") != null && rt.Find("line") != null && rt.Find("face") != null) { toggles++; Assert.AreEqual(ol2, RingWidth(rt, "설정 토글 " + rt.name), 0.01f); }
            Assert.Greater(toggles, 0, "설정 토글(.settings-toggle)을 못 찾았다");
            ProfilePopup.Close(h);
            yield return null;
            LeagueSheet.Open(h);
            yield return null;
            p = PopupLayer.Instance.Find(LeagueSheet.Name);
            int avatars = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "avatar" && rt.parent != null && rt.parent.name.StartsWith("row-", System.StringComparison.Ordinal) && rt.Find("line") != null && rt.Find("face") != null) { avatars++; Assert.AreEqual(ol2, RingWidth(rt, "리그 행 아바타"), 0.01f); }
            Assert.Greater(avatars, 0, "리그 행 아바타(.league-avatar)를 못 찾았다");
            h.Popups.Hide(LeagueSheet.Name);
            yield return null;
            QuestSheet.Open(h);
            yield return null;
            p = PopupLayer.Instance.Find(QuestSheet.Name);
            Assert.IsNotNull(p, "퀘스트 시트");
            int bars = 0;
            foreach (RectTransform rt in p.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "bar" && rt.Find("line") != null && rt.Find("face") != null) { bars++; Assert.AreEqual(ol2, RingWidth(rt, "퀘스트 막대"), 0.01f); }
            Assert.Greater(bars, 0, "퀘스트 막대(.qst-bar)를 못 찾았다");
            h.Popups.Hide(QuestSheet.Name);
            yield return null;
        }

        static RectTransform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root as RectTransform;
            for (int i = 0; i < root.childCount; i++) { RectTransform r = FindDeep(root.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        /// <summary>«테 없는 검정 원판 + 흰 i» 한 자리를 끝까지 재어 본다 — 면 색을 돌려준다.</summary>
        static Color AssertInfoButton(RectTransform btn, string what)
        {
            Assert.IsNotNull(btn, what + ": 정보 버튼 버튼을 못 찾았다");
            Assert.IsNull(btn.Find("ring"), what + ": 정본은 `border: none` 이다 — 고리를 그리면 안 된다");
            Assert.IsNull(btn.Find("line"), what + ": 정본은 `border: none` 이다 — 고리를 그리면 안 된다");
            RectTransform face = btn.Find("face") as RectTransform;
            Assert.IsNotNull(face, what + ": 면(face)이 없다");
            // 고리 짝이 돌아오면 면이 `PopupKit.Inset` 으로 안으로 들어간다 — 0 이 곧 «테 없음» 이다.
            Assert.AreEqual(0f, face.offsetMin.x, 0.01f, what + ": 면이 들어가 있다 — 고리 짝(Inset)이 돌아왔다");
            Assert.AreEqual(0f, face.offsetMax.x, 0.01f, what + ": 면이 들어가 있다 — 고리 짝(Inset)이 돌아왔다");
            Image fi = face.GetComponent<Image>();
            Assert.IsNotNull(fi, what + ": 면 Image");
            TMPro.TextMeshProUGUI g = btn.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            Assert.IsNotNull(g, what + ": 글자(i)");
            Assert.AreEqual("i", g.text, what + ": 정본 글리프는 소문자 i 다(ui.js 1544·2053)");
            Color ink = UiKit.C("pp_paper");
            Assert.AreEqual(ink.r, g.color.r, 0.02f, what + ": 흰 i(정본 3634 `color: var(--pp-paper)` · 5061 `color: #fff`)");
            Assert.AreEqual(ink.g, g.color.g, 0.02f, what + ": 흰 i");
            Assert.AreEqual(ink.b, g.color.b, 0.02f, what + ": 흰 i");
            Assert.Less(fi.color.r + fi.color.g + fi.color.b, 0.4f, what + ": 면은 검정으로 껉 참 원이다(정본 3634·5060)");
            return fi.color;
        }

        /// <summary>
        /// T365 13회차 — 정본은 정보 버튼 를 **두 얼굴**로 쓰고 둘 다 «검정 면 · 테 없음 · 흰 i» 다:
        /// 장비 시트 3634(`--pp-line` = #000) · 대장간 정본 5060(#17181a). 기본 규칙 971(흰 면 + ol1 고리)은 실물에 안 선다.
        /// 두 면을 **나란히** 본다 — 표를 한 키로 뭉뚝그리면 이 자가 먼저 넘어진다.
        /// </summary>
        [UnityTest]
        public IEnumerator 정보_버튼_둘은_테_없는_검정_원판에_흰_i_다()
        {
            yield return Boot();
            float t = 0f;
            while (ForgeHost.Instance == null && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            ForgeHost h = ForgeHost.Instance;
            Assert.IsNotNull(h, "ForgeHost");
            yield return null;

            // ⓐ 장비 시트의 정보 버튼 (ui.js 1544 · style.css 3634)
            Color sheetFace = AssertInfoButton(FindDeep(UiRoot.Instance.Sheet, "info-btn"), "장비 시트 정보 버튼");
            Color wantSheet = UiKit.C(InfoButtonUi.FaceKey("info-btn"));
            Assert.AreEqual(wantSheet.r, sheetFace.r, 0.02f, "장비 시트 정보 버튼 면 = 표값(pp_line)");
            Assert.AreEqual(wantSheet.g, sheetFace.g, 0.02f, "장비 시트 정보 버튼 면 = 표값(pp_line)");
            Assert.AreEqual(wantSheet.b, sheetFace.b, 0.02f, "장비 시트 정보 버튼 면 = 표값(pp_line)");

            // ⓑ 대장간 정본 팝업의 정보 버튼 (ui.js 2053 · style.css 5059)
            ForgeInfoPopup.Open(h);
            yield return null; yield return null;
            Popup info = h.Meta.Popups.Find(ForgeInfoPopup.Name);
            Assert.IsNotNull(info, "대장간 정본 팝업이 열렸다");
            Color fiFace = AssertInfoButton(FindDeep(info.Root, "fi-info-btn"), "대장간 정본 정보 버튼");
            Color wantFi = UiKit.C(InfoButtonUi.FaceKey("fi-info-btn"));
            Assert.AreEqual(wantFi.r, fiFace.r, 0.02f, "대장간 정본 정보 버튼 면 = 표값(pp_ink)");
            Assert.AreEqual(wantFi.g, fiFace.g, 0.02f, "대장간 정본 정보 버튼 면 = 표값(pp_ink)");
            Assert.AreEqual(wantFi.b, fiFace.b, 0.02f, "대장간 정본 정보 버튼 면 = 표값(pp_ink)");

            // 두 면은 같은 검정이 아니다 — 정본이 #000 ↔ #17181a 로 한 단 갈라 적어 둔 자리다.
            Assert.Greater(fiFace.g + fiFace.b, sheetFace.g + sheetFace.b + 0.02f,
                           "대장간 정보 버튼 면(#17181a)은 장비 시트 정보 버튼 면(#000)보다 살짝 밝다 — 표를 한 키로 뭉뚝그리면 여기서 넘어진다");
            h.Meta.Popups.Hide(ForgeInfoPopup.Name);
            yield return null;
        }
    
        /// <summary>
        /// T365 23회차 — 22회차가 KNOWN·«—결함» 으로 적어 둔 자리 중 T415 반납으로 열린 다섯을 고쳤다. 전부 자(`check_box_borders`)가 못 읽거나
        /// 같은 몸통의 다른 테에 가려 «ok» 로 보는 꼴이라 여기서 직접 잰다:
        /// ⓐ 패스 체크 배지 2849 ol2 · 마일스톤 라벨 2803 ol2(3회차 KNOWN) ⓑ 프로필 탭 3077 `border-left: ol3` — 띠 고리가 두 면 사이로 비치는 틈이 Line3 · 오른쪽 고리도 Line3
        /// ⓒ 비교·상세 카드 그림 1856 `.cmp-img` ol2 + 검정 고리(시대색 섞기 아님) ⓓ 펫 상세 타일 5464 1px(= line1_px) ⓔ 시대 막대 체크 4726 ol3(`ForgeUi.AgeBar` · 자동 제련 팝업 제 체크 둘은 T178 lock 뒤).
        /// </summary>
        [UnityTest]
        public IEnumerator 패스_배지와_라벨_프로필_탭_틈_비교_카드_그림_펫_상세_타일_시대_막대_체크의_테는_정본_단이다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            float ol1 = UiKit.L("line_px"), ol2 = UiKit.L("line2_px"), ol3 = UiKit.L("line3_px");
            // ⓐ 패스 — 첫 마일스톤을 수령한 상태로 열어 체크 배지를 세운다
            if (h.PassState.Claimed == null) h.PassState.Claimed = new HashSet<string>();
            h.PassState.Claimed.Add(h.Meta.Pass.Milestones[0].Stage);
            PassPopup.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup pass = PopupLayer.Instance.Find(PassPopup.Name);
            Assert.IsNotNull(pass, "패스 팝업");
            int checks = 0, labels = 0;
            foreach (RectTransform rt in pass.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name == "check" && rt.Find("line") != null && rt.Find("face") != null) { checks++; Assert.AreEqual(ol2, RingWidth(rt, "패스 체크 배지(.pass-badge.check 2849)"), 0.01f); }
                if (rt.name == "label" && rt.Find("line") != null && rt.Find("face") != null && rt.Find("text") != null) { labels++; Assert.AreEqual(ol2, RingWidth(rt, "마일스톤 라벨(.pass-milestone-label 2803)"), 0.01f); }
            }
            Assert.Greater(checks, 0, "수령 체크 배지를 못 찾았다");
            Assert.Greater(labels, 0, "마일스톤 라벨을 못 찾았다");
            PassPopup.Close(h);
            yield return null;
            // ⓑ 프로필 탭 — 두 면(tab-profile · tab-settings)이 띠 안에서 왼쪽 Line3 · 사이 Line3 · 오른쪽 Line3 를 남긴다
            ProfilePopup.Open(h);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup prof = PopupLayer.Instance.Find(ProfilePopup.Name);
            Assert.IsNotNull(prof, "프로필 팝업");
            RectTransform tabs = FindDeep(prof.Root, "tabs");
            Assert.IsNotNull(tabs, "탭 띠(.profile-tabs)");
            RectTransform t1 = (RectTransform)tabs.Find("tab-profile"), t2 = (RectTransform)tabs.Find("tab-settings");
            Assert.IsNotNull(t1); Assert.IsNotNull(t2);
            float W = tabs.sizeDelta.x;
            Assert.AreEqual(ol3, t1.anchoredPosition.x, 0.01f, "첫 칸 왼쪽의 띠 고리 = ol3");
            Assert.AreEqual(ol3, t2.anchoredPosition.x - (t1.anchoredPosition.x + t1.sizeDelta.x), 0.01f, "두 칸 사이 선(3077 border-left ol3) = ol3 — 22회차 셈 1.5·Line3 였던 자리");
            Assert.AreEqual(ol3, W - (t2.anchoredPosition.x + t2.sizeDelta.x), 0.01f, "오른쪽 끝의 띠 고리 = ol3 — 22회차 셈 .5·Line3 였던 자리");
            // T33 100회차 — **같은 축의 세로를 아무도 안 물었다.** 22회차가 가로 셋(왼·사이·오른)을 ol3 로 맞췄고 이 칸도 그 셋만 쟀는데,
            //   `ProfilePopup.Tab` 은 면을 `yTop = 0` 에 놓아 **위 고리가 0px** 이고 아래만 2·Line3 였다(런 1483 `screen_profile.png` 실측:
            //   띠 y 709~751 중 위 키라인이 폭 전체에서 0 · 아래 5~6px). 정본 3067 `.profile-tabs { border: var(--ol3) solid }` + 3068 `overflow: hidden`
            //   이라 네 변 모두 ol3 가 보여야 한다 — 그 두 칸을 여기 보탠다(`Place` 는 `anchoredPosition.y = -yTop` 이라 위 고리 = `-y`).
            float H = tabs.sizeDelta.y;
            Assert.AreEqual(ol3, -t1.anchoredPosition.y, 0.01f, "띠 위쪽 고리 = ol3 — 100회차까지 0px 이던 자리(정본 3067 사방 ol3)");
            Assert.AreEqual(ol3, H - (-t1.anchoredPosition.y + t1.sizeDelta.y), 0.01f, "띠 아래쪽 고리 = ol3 — 100회차까지 2·Line3 였던 자리");
            Assert.AreEqual(-t1.anchoredPosition.y, -t2.anchoredPosition.y, 0.01f, "두 칸의 위 고리가 같다");
            ProfilePopup.Close(h);
            yield return null;
            // ⓒ 비교·상세 카드 — 장비 하나를 장착하고 상세 팝업(같은 ItemCard 조각)을 연다
            ForgeHost fh = ForgeHost.Instance;
            Assert.IsNotNull(fh, "ForgeHost");
            ForgeItem cur = fh.Engine.RollItem();
            fh.GearSys.Equip(cur);
            yield return null;
            GearDetailPopup.Open(fh, cur.Slot);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Popup gd = fh.Meta.Popups.Find(GearDetailPopup.Name);
            Assert.IsNotNull(gd, "장비 상세 팝업");
            int tiles = 0;
            foreach (RectTransform rt in gd.Root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name != "tile" || rt.Find("frame") == null) continue;
                RectTransform frame = (RectTransform)rt.Find("frame");
                tiles++;
                Assert.AreEqual(ol2, RingWidth(frame, "비교 카드 그림(.cmp-img 1856)"), 0.01f);
                Color lc = frame.Find("line").GetComponent<Image>().color;
                Assert.AreEqual(UiKit.C("pp_line"), lc, "비교 카드 그림의 고리는 검정 pp-line(1856) — 시대색 섞기가 아니다");
            }
            Assert.Greater(tiles, 0, "카드 그림 타일(tile/frame)을 못 찾았다");
            fh.Meta.Popups.Hide(GearDetailPopup.Name);
            yield return null;
            // ⓓ 펫 상세 타일 — 펫 하나를 넣고 소환 탭 → 상세를 연다
            for (int i = 0; i < 600 && !(PetSkillHost.Ready && SkillPetSheet.Instance != null); i++) yield return null;
            Assert.IsTrue(PetSkillHost.Ready, "PetSkillHost");
            PetSkillHost ph = PetSkillHost.Instance;
            ph.Pets.State.Pets.Add(new Forge.Core.Pets.Pet { Name = "Cat", Rarity = "common", Stars = 1 });
            TabBar tb = UiRoot.Instance.TabBar;
            if (tb.ActiveTab != "summon") tb.OnTab("summon");
            yield return null;
            SkillPetSheet sheet = SkillPetSheet.Instance;
            sheet.Switch(SkillPetSheet.SubPets);
            yield return null;
            sheet.Pets.OpenPetDetail(ph.Pets.State.Pets.Count - 1);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Transform detail = sheet.Modal.Find(PetPanel.DetailModal).Content;
            Assert.IsNotNull(detail, "펫 상세");
            RectTransform petd = FindDeep(detail, "tile-face");
            Assert.IsNotNull(petd, "펫 상세 타일(.petd-tile)");
            Assert.AreEqual(PetSkillStyle.L("line1_px"), RingWidth(petd, "펫 상세 타일(5464 1px)"), 0.01f);
            Assert.Less(PetSkillStyle.L("line1_px"), PetSkillKit.Line3, "1px 은 격자 타일의 ol3 보다 얇다");
            sheet.Modal.Close(PetPanel.DetailModal);
            yield return null;
            ph.Pets.State.Pets.RemoveAll(p => p.Name == "Cat" && p.Stars == 1);
            tb.Switch(null);
            yield return null;
            // ⓔ 시대 막대 체크(자동 제련 팝업의 열 시대 행 · ForgeUi.AgeBar)
            fh.S.BestChapter = 3; fh.S.BestStage = 1; fh.S.ForgeLevel = 29;
            fh.Pull();
            Assert.IsTrue(fh.AutoForgeUnlocked, "2-10 뒤 해금");
            ForgeAutoPopup.Open(fh);
            yield return null; yield return null;
            Popup auto = fh.Meta.Popups.Find(ForgeAutoPopup.Name);
            Assert.IsNotNull(auto, "자동 제련 팝업");
            int ageChecks = 0;
            foreach (string age in fh.Defs.Ages)
            {
                RectTransform bar = FindDeep(auto.Root, "af-age-" + age);   // 런 1250 빨강: 자동 제련 막대는 `af-age-<age>`(ForgeAutoPopup 78 · 정보 팝업의 `age-<age>` 와 다르다)
                if (bar == null) continue;
                Transform box = bar.Find("check/box");
                if (box == null) continue;
                ageChecks++;
                Assert.AreEqual(ol3, RingWidth(box, "시대 막대 체크 " + age + "(.af-check 4726)"), 0.01f);
            }
            Assert.Greater(ageChecks, 0, "시대 막대의 체크(af-check)를 못 찾았다");
            Assert.Greater(ol3, ol1, "ol3 > ol1 — 전엔 Line(ol1) 이었다");
            fh.Meta.Popups.Hide(ForgeAutoPopup.Name);
            yield return null;
        }
    
        /// <summary>T365 26회차 — 정본 3249 `.chat-preview-badge { border: var(--ol15) }` = 1.5 CSS px. 정본에 이 단은 이 한 자리뿐이라 카탈로그에 `line15_px`(3) 를 더해 그 값으로 그린다(전엔 ol1 · 2회차 KNOWN).</summary>
        [UnityTest]
        public IEnumerator 채팅_미리보기_배지의_테는_정본_ol15_다()
        {
            yield return Boot();
            float ol1 = UiKit.L("line_px"), ol15 = UiKit.L("line15_px"), ol2 = UiKit.L("line2_px");
            Assert.Greater(ol15, ol1); Assert.Less(ol15, ol2);
            RectTransform badge = FindDeep(UiRoot.Instance.transform, "chat-preview-badge");
            Assert.IsNotNull(badge, "채팅줄 «99» 배지");
            Transform bg = badge.Find("bg");
            Assert.IsNotNull(bg, "배지 안쪽 면(bg)");
            RectTransform brt = (RectTransform)bg;
            Assert.AreEqual(ol15, brt.offsetMin.x, 0.01f, "배지 고리 폭 = line15_px(1.5 CSS px · 3249)");
            Assert.AreEqual(-ol15, brt.offsetMax.x, 0.01f);
        }

        /// <summary>
        /// T365 28회차 — 22회차가 KNOWN 으로 적어 둔 마지막 다섯(T178 lock 뒤였다): ⓐ 자동 제련 팝업 제 체크 둘(계속하기 `af-check-continue/box` · 옵션 줄 `check/box`) 4726 **ol3**
        /// ⓑ 하단 블록 위 키라인 4777 `.af-bottom { border-top: var(--ol3) }` — `af-bottom-line`(높이 ol3 · 위에 붙고 카드 패딩만큼 양옆으로 넘친다)
        /// ⓒ 필터 토글 4759~4769 — 트랙 **ol3** · 손잡이 **ol3** · 손잡이 1.631rem 정원이 트랙(1.269rem)보다 크고 닻은 왼쪽(0)에 오프셋(꺼짐 −.846 / 켜짐 1.027rem + 반지름)
        /// ⓓ 장비 상세 머리 3685 `.idet-icon { border: var(--ol2) }` — `idet-icon/frame` 고리 ol2(전엔 ItemTile 기본 ol3).
        /// </summary>
        [UnityTest]
        public IEnumerator 자동_제련_체크_둘과_하단_키라인_필터_토글_장비_상세_머리의_테는_정본_단이다()
        {
            yield return Boot();
            float ol1 = UiKit.L("line_px"), ol2 = UiKit.L("line2_px"), ol3 = UiKit.L("line3_px");
            float rem = PopupKit.Rem;
            ForgeHost fh = ForgeHost.Instance;
            fh.S.BestChapter = 3; fh.S.BestStage = 1; fh.S.ForgeLevel = 29;
            fh.Pull();
            Assert.IsTrue(fh.AutoForgeUnlocked, "2-10 뒤 해금");
            ForgeAutoPopup.Open(fh);
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Popup auto = fh.Meta.Popups.Find(ForgeAutoPopup.Name);
            Assert.IsNotNull(auto, "자동 제련 팝업");
            // ⓐ 체크 둘
            RectTransform cont = FindDeep(auto.Root, "af-check-continue");
            Assert.IsNotNull(cont, "계속하기 체크(af-check-continue)");
            Assert.AreEqual(ol3, RingWidth(cont.Find("box"), "계속하기 체크(.af-check 4726)"), 0.01f);
            int subChecks = 0;
            foreach (RectTransform rt in auto.Root.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "check" && rt.Find("box") != null && rt.parent != null && rt.parent.name.StartsWith("af-sub-", System.StringComparison.Ordinal))
                { subChecks++; Assert.AreEqual(ol3, RingWidth(rt.Find("box"), "옵션 줄 체크 " + rt.parent.name + "(.af-check 4726)"), 0.01f); }
            Assert.Greater(ol3, ol1, "ol3 > ol1 — 전엔 Line(ol1) 이었다");
            // ⓑ 하단 키라인
            RectTransform bottom = FindDeep(auto.Root, "af-bottom");
            Assert.IsNotNull(bottom, "하단 블록(af-bottom)");
            RectTransform bl = (RectTransform)bottom.Find("af-bottom-line");
            Assert.IsNotNull(bl, "하단 블록 위 키라인(af-bottom-line · 4777)");
            Assert.AreEqual(ol3, bl.sizeDelta.y, 0.01f, "키라인 높이 = ol3");
            Assert.AreEqual(1f, bl.anchorMin.y, 1e-4f, "위에 붙는다(border-top)");
            Assert.AreEqual(1f, bl.anchorMax.y, 1e-4f);
            Assert.Greater(bl.sizeDelta.x, 0f, "정본 margin -.8rem — 카드 패딩만큼 양옆으로 넘친다");
            Color lineC = bl.GetComponent<Image>().color, wantC = UiKit.C("pp_line");
            Assert.AreEqual(wantC.r, lineC.r, 0.01f, "키라인 색 = pp_line"); Assert.AreEqual(wantC.g, lineC.g, 0.01f); Assert.AreEqual(wantC.b, lineC.b, 0.01f);
            // ⓒ 필터 토글
            RectTransform tg = FindDeep(auto.Root, "af-toggle");
            Assert.IsNotNull(tg, "필터 토글(af-toggle)");
            Assert.AreEqual(ol3, RingWidth(tg, "필터 토글 트랙(.af-toggle 4761)"), 0.01f);
            RectTransform knob = (RectTransform)tg.Find("knob");
            Assert.IsNotNull(knob, "손잡이(knob)");
            // 손잡이는 제 Image 가 곧 검정 고리이고 안에 «face» 만 있다(설정 토글과 같은 꼴) — 그 면의 offset 이 고리 폭이다
            RectTransform knobFace = (RectTransform)knob.Find("face");
            Assert.IsNotNull(knobFace, "손잡이 면(face)");
            Assert.AreEqual(ol3, knobFace.offsetMin.x, 0.01f, "필터 토글 손잡이 고리 폭(.af-toggle .knob 4765) = ol3");
            Assert.AreEqual(-ol3, knobFace.offsetMax.x, 0.01f);
            float tw = ForgeAutoStyle.L("af_toggle_w_rem") * rem, th = ForgeAutoStyle.L("af_toggle_h_rem") * rem, kd = ForgeAutoStyle.L("af_knob_rem") * rem;
            Assert.AreEqual(tw, tg.sizeDelta.x, 0.01f, "트랙 폭 1.873rem(4760)");
            Assert.AreEqual(th, tg.sizeDelta.y, 0.01f, "트랙 높이 1.269rem(4760)");
            Assert.AreEqual(kd, knob.sizeDelta.x, 0.01f, "손잡이 지름 1.631rem(4764)");
            Assert.AreEqual(kd, knob.sizeDelta.y, 0.01f, "손잡이는 정원");
            Assert.Greater(kd, th, "손잡이가 트랙보다 커서 위아래로 넘친다(정본 주석 4749 «트랙 위아래로 3px 씩»)");
            Assert.AreEqual(0f, knob.anchorMin.x, 1e-4f, "닻은 늘 왼쪽(0) — 자리는 오프셋이 정한다");
            float offX = ForgeAutoStyle.L("af_knob_off_rem") * rem + kd * 0.5f, onX = ForgeAutoStyle.L("af_knob_on_rem") * rem + kd * 0.5f;
            bool atOff = Mathf.Abs(knob.anchoredPosition.x - offX) < 0.01f, atOn = Mathf.Abs(knob.anchoredPosition.x - onX) < 0.01f;
            Assert.IsTrue(atOff || atOn, "손잡이 가운데 = 꺼짐 −.846rem / 켜짐 1.027rem + 반지름(4765·4769 · 바깥면 기준) — 실측 " + knob.anchoredPosition.x.ToString("0.0") + " ↔ " + offX.ToString("0.0") + " / " + onX.ToString("0.0"));
            Assert.Less(offX - kd * 0.5f, 0f, "꺼짐 손잡이는 트랙 왼쪽 밖으로 나간다(정본 주석 4750 «OFF 트랙 왼쪽 밖 −14px»)");
            Assert.Greater(onX + kd * 0.5f, tw, "켜짐 손잡이는 트랙 오른쪽 밖으로 나간다(«ON … 오른쪽 밖 13px»)");
            fh.Meta.Popups.Hide(ForgeAutoPopup.Name);
            yield return null;
            // ⓓ 장비 상세 머리
            string age = fh.Defs.Ages[0];
            string wt = fh.Engine.WeaponsOfAge(age)[0];
            ForgeInfoPopup.OpenDetail(fh, age, "weapon", 0, wt);
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            Popup det = fh.Meta.Popups.Find(ForgeInfoPopup.ItemName);
            Assert.IsNotNull(det, "장비 상세 팝업");
            RectTransform idet = FindDeep(det.Root, "idet-icon");
            Assert.IsNotNull(idet, "상세 머리 타일(idet-icon)");
            Transform frame = idet.Find("frame");
            Assert.IsNotNull(frame, "타일 틀(frame)");
            Assert.AreEqual(ol2, RingWidth(frame, "상세 머리 타일(.idet-icon 3685)"), 0.01f);
            Assert.Less(ol2, ol3, "ol2 < ol3 — 전엔 ItemTile 기본 Line3 였다");
            fh.Meta.Popups.Hide(ForgeInfoPopup.ItemName);
            yield return null;
        }
    }
}
