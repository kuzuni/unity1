using UnityEngine;
using Forge.Game;
using Forge.Game.Ui;
using Forge.Game.Gallery;

namespace Forge.Tests.PlayMode
{
    /// <summary>
    /// T490 — 판정 PNG 를 굽는 **공용 자리**. §1 «실제 화면을 본다» 는 조형·연출을 바꾼 자리마다 PNG 를 요구하는데,
    /// 그 50줄이 자 파일마다 복사돼 **열 벌**이 됐고 그 사이에 **조용히 벌어졌다**(T178 50회차 등재 · 아래 «벌어진 자리»).
    /// `PlayLog`·`RedLog` 와 같은 «자끼리 쓰는 도우미» 자리다.
    ///
    /// 두 꼴이 있고 **둘 다 뜻이 있다** — 하나로 합치지 마라:
    /// <list type="bullet">
    /// <item><see cref="Capture"/> — **UI 층만** 찍는다(`cullingMask` 를 UI 한 층으로 **덮어쓴다** · URP 추가 데이터를 안 옮긴다). 겹·색·자리를 재는 자리가 쓴다.</item>
    /// <item><see cref="CaptureWithWorld"/> — 3D 띠를 **같이** 찍는다(`cullingMask` 에 UI 층을 **더하고** <see cref="ShotCam.CopyUrp"/> 로 URP 추가 데이터를 옮긴다). 무대 위 연출(보스 경고 꼴)이 쓴다.</item>
    /// <item><see cref="CaptureAppBox"/> — UI 층만, 그러나 **채점 샷과 같은 9:16 자**(<see cref="AppBoxW"/>×<see cref="AppBoxH"/>)로 찍는다. 화소를 **재는** 자리가 쓴다.</item>
    /// </list>
    ///
    /// ⚑ **T551 3회차 — 왜 9:16 갈래가 따로 있나**: 위 두 꼴은 RT 를 `Screen.width/height` 로 잡는데 CI 러너의 그 값은 **640×480** 이다.
    /// 그 꼴로 찍은 진단 샷에서는 앱 상자가 폭의 절반(270px)으로 줄어 `ol2` 키라인이 **1화소**로 떨어지고, 화소 격자에 반만 걸친 변이
    /// 검정이 아니라 **회색(휘도 130~188)** 으로 난다 — 2회차 실측에서 `tools/check_keyline_ring.py` 가 24칸 **전부** 를 «못 쟀다» 로 낸 까닭이다
    /// (병목 184 는 구멍이 아니라 반만 덮인 선이었다). 채점 샷(<c>UiShotsTests.ShotW/H</c> = 540×960)은 `safeArea` 를 꽂아 **앱 상자가 RT 를 꽉 채우고**
    /// 키라인이 2화소가 된다. 이 갈래는 그 길을 그대로 쓴다 — 곧 «그림을 남긴다» 가 아니라 **«재는 자가 읽을 수 있는 그림을 남긴다»** 가 뜻이다.
    /// 재지 않는 진단 샷은 <see cref="Capture"/> 그대로 쓰면 된다(싸다).
    ///
    /// ⚠ **함정 셋** — 복사본마다 손으로 고쳐 오던 것이라 여기 한 번만 적는다:
    /// <list type="number">
    /// <item><b>T135 ⓑ</b> — 판정 PNG 는 **카드 팝이 끝난 모습**이어야 한다(<see cref="CardPop.SettleAll"/> · T128 ⓒ 와 같은 갈래).</item>
    /// <item><b>T349 4회차</b> — UI 만 찍는 꼴에 **URP 포스트를 켜지 마라**: 정본은 `filter` 를 `#game3d` 에만 걸고 HUD·패널·팝업엔 안 건다(T357).
    ///       3회차에 켰다가 순백 코어가 rgb 215 로 내려가 자가 빨갰다. 반대로 3D 띠를 **같이** 찍는 꼴은 `CopyFrom` 이 URP 추가 데이터
    ///       (`renderPostProcessing`·`volumeLayerMask`·`antialiasing`·`renderShadows`)를 **안 옮기므로** `CopyUrp` 가 있어야 한다(런 503 실측).</item>
    /// <item><b>T124</b> — 저장이 실패해도 자를 넘어뜨리지 않는다(`try` 로 삼키고 콘솔에 한 줄). 촬영은 판정의 **곁**이라 저장 실패가 단언을 가리면 안 된다.</item>
    /// </list>
    ///
    /// **벌어진 자리(2026-11-26 실측 · 열 벌 전수)**: UI 만 찍는 아홉 중 <c>CardPop.SettleAll()</c> 을 가진 것이 **둘뿐**이었다
    /// (`SurfaceArtTests`·`AgePatternTests`) — 나머지 일곱은 T135 ⓑ 가 든 뒤에도 그대로였다. 바로 이 절이 막으려는 병이다.
    /// 옮기는 차례는 T490 절대로 **그 파일이 열리는 회차마다 한 줄씩**이다(열 파일이 저마다 다른 축의 임자 것이라 한꺼번에 하면 lock 과 부딪힌다).
    /// </summary>
    public static class PlayShot
    {
        /// <summary>9:16 갈래의 촬영 크기 — 채점 샷(<c>UiShotsTests.ShotW/H</c>)과 **같은 수여야 한다**(T551 3회차).</summary>
        public const int AppBoxW = 540, AppBoxH = 960;

        /// <summary>UI 층만 찍어 <c>ui-screens/&lt;saveAs&gt;.png</c> 로 굽는다(위 함정 셋이 여기 들어 있다).</summary>
        public static void Capture(string saveAs) { Shoot(saveAs, false, 0, 0); }

        /// <summary>3D 띠까지 같이 찍는다 — 무대 위 연출을 재는 자리만 쓴다(보스 경고 꼴).</summary>
        public static void CaptureWithWorld(string saveAs) { Shoot(saveAs, true, 0, 0); }

        /// <summary>
        /// T551 — UI 층만, **채점 샷과 같은 9:16**(<see cref="AppBoxW"/>×<see cref="AppBoxH"/>)으로 찍어 **화소를 잴 수 있게** 굽는다.
        /// `safeArea` 를 그 크기로 꽂으므로 앱 상자가 RT 를 꽉 채운다(<c>UiRoot.Layout</c> 이 앱 상자를 `EffectiveSafeArea` 에서 세운다).
        /// 꽂은 값은 **부르기 전 것으로 되돌린다**(null 로 밀면 노치 촬영 중인 자의 상태를 뺏는다).
        /// </summary>
        /// <returns>구운 PNG 의 경로(저장이 실패하면 null — 함정 ⑶).</returns>
        public static string CaptureAppBox(string saveAs) { return Shoot(saveAs, false, AppBoxW, AppBoxH); }

        static string Shoot(string saveAs, bool withWorld, int boxW, int boxH)
        {
            CardPop.SettleAll();   // 함정 ⑴ T135 ⓑ
            UiRoot root = UiRoot.Instance;
            Canvas canvas = root.Canvas;
            RenderMode prevMode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;
            RenderTexture prevActive = RenderTexture.active;
            Rect? prevSafe = UiRoot.SafeAreaOverride;
            bool box = boxW > 0 && boxH > 0;
            int w = box ? boxW : Mathf.Max(64, Screen.width), h = box ? boxH : Mathf.Max(64, Screen.height);
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            string saved = null;
            GameObject camGo = new GameObject("playshot-cam");
            Camera cam = camGo.AddComponent<Camera>();
            try
            {
                // T551 — 9:16 갈래: 앱 상자가 RT 를 꽉 채우도록 safeArea 를 촬영 크기로 꽂는다(`UiShotsTests` 와 같은 길).
                if (box) UiRoot.OverrideSafeArea(new Rect(0f, 0f, boxW, boxH));
                if (Camera.main != null) cam.CopyFrom(Camera.main);
                // 함정 ⑵ T349 — 3D 를 같이 찍을 때만 URP 추가 데이터를 옮긴다.
                if (withWorld) ShotCam.CopyUrp(Camera.main, cam);
                cam.rect = new Rect(0f, 0f, 1f, 1f);
                cam.targetTexture = rt;
                cam.ResetProjectionMatrix();
                int ui = 1 << canvas.gameObject.layer;
                cam.cullingMask = withWorld ? (cam.cullingMask | ui) : ui;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                root.Layout();
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
                tex.Apply(false);
                // 함정 ⑶ T124 — 저장 실패는 삼킨다(판정의 곁이다).
                try { saved = GallerySheet.Save(tex, saveAs); } catch (System.Exception e) { Debug.Log("[T490] PNG 저장 생략: " + e.Message); }
                if (box) Debug.Log("[T551] 9:16 촬영 " + w + "x" + h + " · " + saveAs + " · 앱 상자 " + UiRoot.Instance.AppScreenRect);
                Object.Destroy(tex);
            }
            finally
            {
                RenderTexture.active = prevActive;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                if (box) UiRoot.OverrideSafeArea(prevSafe);
                root.Layout();
                cam.targetTexture = null;
                Object.Destroy(camGo);
                Object.Destroy(rt);
            }
            return saved;
        }
    }
}
