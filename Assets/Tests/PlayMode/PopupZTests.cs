using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Forge.Core.Save;
using Forge.Game;
using Forge.Game.Ui;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T346 — 정본이 탭바 위(z 40 > `#tabbar` 30)에 띄우는 팝업이 클론에서도 위 층(`modals-over`)에 서는가.
    /// 기준은 코드의 수가 아니라 표 <c>PopupZUi.json</c> — 팝업을 실제로 열어 뿌리의 부모 층을 표와 견준다.
    /// 자기 파일인 이유: `OfflinePopupTests`·`ChatShareIconTests` 는 다른 절의 자리다(check_claim_scope).
    /// </summary>
    public class PopupZTests
    {
        private static void DeleteSave()
        {
            try
            {
                string p = System.IO.Path.Combine(Application.persistentDataPath, (SaveIo.Defs != null ? SaveIo.Defs.SaveKey : "forgeclone_save_v1") + ".json");
                if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
            catch (System.Exception) { /* 저장소 접근 실패는 무시 */ }
        }

        [TearDown]
        public void CleanSave() { DeleteSave(); }

        private static IEnumerator Boot()
        {
            DeleteSave();
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
            float t = 0f;
            while (!(MetaHost.Ready && PopupLayer.Instance != null) && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(MetaHost.Ready, "MetaHost 가 15초 안에 준비되지 않았다 (SaveIo → meta.json)");
            Assert.IsNotNull(PopupLayer.Instance, "팝업 층이 서지 않았다");
            yield return null;
        }

        /// <summary>열린 팝업의 뿌리가 표대로의 층에 있는가 — 위 층이면 `modals-over` 의 자식, 아니면 그 밖.</summary>
        private static void AssertLayer(string name)
        {
            Popup p = PopupLayer.Instance.Find(name);
            Assert.IsNotNull(p, name + " 팝업이 안 열렸다");
            bool wantAbove = PopupZUi.AboveTabBar(name);
            bool isAbove = p.Root.parent == PopupLayer.Instance.OverLayer;
            Assert.AreEqual(wantAbove, isAbove,
                name + ": 정본 z " + PopupZUi.Z(name) + " ↔ 탭바 z " + PopupZUi.TabbarZ + " 이므로 " + (wantAbove ? "탭바 위 층(modals-over)" : "탭바 아래 층(modals)") + " 이어야 한다");
            Assert.AreEqual(wantAbove, p.AboveTabBar, name + ": Popup.AboveTabBar 표시가 층과 다르다");
        }

        /// <summary>
        /// T33 88회차 — 토스트 레인은 **모든 모달 위가 아니다**: 정본 1925 `#toasts { z-index: 30 }` 이고
        /// 탭바 위 층의 모달들은 **40**(3783)이라 그 모달이 열려 있으면 토스트가 그 **아래**다.
        /// 클론 층은 둘(`modals` 탭바 아래 · `modals-over` 위)이라 토스트는 **그 사이**에 서야 한다 —
        /// 곧 형제 차례로 `modals` &lt; `toasts` &lt; `modals-over` 다. 표가 그 자리를 정한다(수는 `PopupZUi.json`).
        /// </summary>
        [UnityTest]
        public IEnumerator 토스트_레인은_탭바_위_모달_아래_정본_z_30_자리에_선다()
        {
            yield return Boot();
            // 표 — 정본 토스트 z(30)는 탭바(30)와 같고 탭바 위 층(40)보다 작다
            Assert.AreEqual(30, PopupZUi.ToastsZ, "표: #toasts 는 z 30(정본 1925)");
            Assert.IsFalse(PopupZUi.ToastsAboveOverLayer, "표: 토스트는 탭바 위 층(40)보다 아래다");
            Assert.IsTrue(PopupZUi.ToastsZ >= PopupZUi.TabbarZ, "표: 토스트는 탭바와 같거나 위다(정본 둘 다 30)");

            PopupLayer L = PopupLayer.Instance;
            Assert.IsNotNull(L, "팝업 층");
            int under = L.UnderLayer.GetSiblingIndex();
            int toasts = L.ToastLane.GetSiblingIndex();
            int over = L.OverLayer.GetSiblingIndex();
            Assert.Greater(toasts, under, "토스트는 탭바 아래 모달 층(.modal 20)보다 위다 — 정본 30 > 20");
            Assert.Less(toasts, over, "토스트는 탭바 위 모달 층(40)보다 **아래**다 — 정본 30 < 40");
            // 전투 레인은 따로다(정본 1932 가 모달이 열린 동안 19 로 내린다 · T138) — 모달 층보다 아래
            Assert.Less(L.CombatLane.GetSiblingIndex(), under, "전투 레인은 모달 층 아래(정본 19 < 20)");
            yield return null;
        }

        /// <summary>
        /// T33 101회차 — 88회차가 «작은 묶음 아홉» 으로 뽑아 둔 ⓐ: **`.equip-cell` 안 세 층**이다.
        /// 정본 **927** `.equip-cell[data-age]::before { z-index: 0 }`(DOM 선행이라 썸네일 뒤) · **935** `.cell-img { z-index: 0 }` ·
        /// **954~962** `.cell-star { z-index: 1 }` · **936~946** `.cell-lv { z-index: 2 }` — 곧 **별이 Lv 아래**다.
        /// 클론은 세 자리가 전부 `LvBadge` → `StarBadge` 순으로 불러 **별이 위**였다(유니티는 뒤 형제가 위).
        /// 이 칸은 둘을 같이 잰다 — ⓐ 차례(별 &lt; Lv)와 ⓑ **그 둘이 실제로 겹치는가**(결정 909 의 ⓒ: 안 겹치면 차례는 화소를 안 바꾼다).
        /// </summary>
        [UnityTest]
        public IEnumerator 장비_칸의_별은_정본_z_대로_Lv_배지_아래에_선다()
        {
            yield return Boot();
            PopupLayer L = PopupLayer.Instance;
            Assert.IsNotNull(L, "팝업 층");
            RectTransform tile = UiKit.Box(L.transform, "t33-101-tile");
            UiKit.Anchor(tile, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 71f, 71f);
            // 호출 순서는 **지금 호출부와 같게** 둔다(Lv 먼저 · 별 나중) — 공장이 스스로 맞춰야 참이 된다
            TextMeshProUGUI lv = ForgeUi.LvBadge(tile, 29.0, 71f);
            TextMeshProUGUI star = ForgeUi.StarBadge(tile, 2, 71f);
            Assert.IsNotNull(lv, "Lv 배지");
            Assert.IsNotNull(star, "★ 배지(별 2개)");
            Canvas.ForceUpdateCanvases();
            yield return null;
            // ⓐ 차례 — 유니티 UI 는 **뒤 형제가 위**라 별의 색인이 Lv 보다 작아야 한다(정본 1 < 2)
            Assert.Less(star.rectTransform.GetSiblingIndex(), lv.rectTransform.GetSiblingIndex(),
                "정본 954~962 `.cell-star { z-index: 1 }` < 936~946 `.cell-lv { z-index: 2 }` — 별이 Lv 아래다(뒤 형제가 위)");
            // ⓑ 겹치는가 — 안 겹치면 차례는 화소를 안 바꾼다(결정 909). 별은 칸 아래끝에 걸터앉고 Lv 는 그 위에 붙는다
            Vector3[] sc = new Vector3[4], lc = new Vector3[4];
            star.rectTransform.GetWorldCorners(sc);
            lv.rectTransform.GetWorldCorners(lc);
            float sTop = sc[1].y, lBot = lc[0].y;
            Assert.Greater(sTop, lBot,
                "별 상자 위끝이 Lv 상자 아래끝보다 높다 = 둘이 겹친다 — 겹치지 않으면 이 차례는 화소를 안 바꾼다(결정 909 ⓒ · 겹침 ≈ .6·글자크기 − .08·칸)");
            Object.Destroy(tile.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 오프라인_프로필_팝업은_정본_z_표대로_탭바_위_층에_선다()
        {
            yield return Boot();
            MetaHost h = MetaHost.Instance;

            // 표 자체 — 정본 3781 이 이 둘을 탭바(3766) 위에 둔다 · 장비 상세(1726)는 아래
            Assert.IsTrue(PopupZUi.AboveTabBar(OfflinePopup.Name), "표: #offline-modal 은 탭바 위");
            Assert.IsTrue(PopupZUi.AboveTabBar(ProfilePopup.Name), "표: #profile-modal 은 탭바 위");
            Assert.IsFalse(PopupZUi.AboveTabBar(GearDetailPopup.Name), "표: #gear-detail-modal 은 탭바 아래");
            Assert.Greater(PopupLayer.Instance.OverLayer.GetSiblingIndex(), UiRoot.Instance.TabBand.GetSiblingIndex(), "modals-over 는 탭 띠보다 뒤(위) 형제");

            OfflinePopup.Show(h, Offline.RewardFor(SaveIo.Defs, 3600, SaveIo.Mults));
            yield return null;
            AssertLayer(OfflinePopup.Name);
            OfflinePopup.Close(h);
            yield return null;
            Assert.IsFalse(h.Popups.IsOpen(OfflinePopup.Name));

            ProfilePopup.Open(h);
            yield return null;
            AssertLayer(ProfilePopup.Name);
            ProfilePopup.Close(h);
            yield return null;
            Assert.IsFalse(h.Popups.IsOpen(ProfilePopup.Name));
        }

        [UnityTest]
        public IEnumerator 진행_패스_팝업은_정본_z_표대로_탭바_위_층에_선다()
        {
            // T346 2회차 — 정본 3781 `#pass-modal { z-index: 40 }` > 탭바 30. 1회차가 «T345 lock 뒤» 로 남긴 자리(PassPopup.cs:20).
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            Assert.IsTrue(PopupZUi.AboveTabBar(PassPopup.Name), "표: #pass-modal 은 탭바 위");
            PassPopup.Open(h);
            yield return null;
            AssertLayer(PassPopup.Name);
            // 딤이 탭 띠를 덮는다 — 위 층(modals-over)은 탭 띠보다 뒤 형제라 그 안의 딤이 여섯 칸 네비 위에 그려진다
            Popup p = PopupLayer.Instance.Find(PassPopup.Name);
            Assert.Greater(p.Root.parent.GetSiblingIndex(), UiRoot.Instance.TabBand.GetSiblingIndex(), "패스 팝업 층이 탭 띠보다 위에 그려진다");
            PassPopup.Close(h);
            yield return null;
            Assert.IsFalse(h.Popups.IsOpen(PassPopup.Name));
        }

        [UnityTest]
        public IEnumerator 채팅_화면은_정본_z_표대로_탭바_위_층에_선다()
        {
            // T346 3회차 — 정본 3787 `#chat-modal { z-index: 40 }` > 탭바 30. 1회차가 «lock 뒤» 로 남긴 자리(ChatScreen.cs:30 · T345 반납으로 풀렸다).
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            Assert.IsTrue(PopupZUi.AboveTabBar(ChatScreen.Name), "표: #chat-modal 은 탭바 위");
            Hud.Instance.ChatButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(h.Popups.IsOpen(ChatScreen.Name), "채팅 줄 → 전체화면 채팅");
            AssertLayer(ChatScreen.Name);
            Popup p = PopupLayer.Instance.Find(ChatScreen.Name);
            Assert.Greater(p.Root.parent.GetSiblingIndex(), UiRoot.Instance.TabBand.GetSiblingIndex(), "채팅 층이 탭 띠보다 위에 그려진다(딤이 여섯 칸 네비를 덮는다)");
            ChatScreen.Close(h);
            yield return null;
            Assert.IsFalse(h.Popups.IsOpen(ChatScreen.Name));
        }

        [UnityTest]
        public IEnumerator 플레이어_정보_팝업은_정본_z_표대로_탭바_위_층에_선다()
        {
            // T346 4회차 — 정본 3782 `#player-info-modal { z-index: 40 }` > 탭바 30. 1회차가 «T178 lock 뒤» 로 남긴 마지막 자리(PlayerInfoPopup.cs:114).
            yield return Boot();
            MetaHost h = MetaHost.Instance;
            Assert.IsTrue(PopupZUi.AboveTabBar(PlayerInfoPopup.Name), "표: #player-info-modal 은 탭바 위");
            PlayerInfoPopup.Open(h);
            yield return null;
            Assert.IsTrue(h.Popups.IsOpen(PlayerInfoPopup.Name), "플레이어 정보 팝업이 열린다");
            AssertLayer(PlayerInfoPopup.Name);
            Popup p = PopupLayer.Instance.Find(PlayerInfoPopup.Name);
            Assert.Greater(p.Root.parent.GetSiblingIndex(), UiRoot.Instance.TabBand.GetSiblingIndex(), "플레이어 정보 층이 탭 띠보다 위에 그려진다(딤이 여섯 칸 네비를 덮는다)");
            PlayerInfoPopup.Close(h);
            yield return null;
            Assert.IsFalse(h.Popups.IsOpen(PlayerInfoPopup.Name));
        }
    }
}
