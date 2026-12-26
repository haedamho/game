package com.ohsang.play.haedamho;

import android.app.Activity;
import android.content.pm.PackageManager;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.unity3d.player.UnityPlayer;

/** 보상 광고 한 개를 미리 받아 두고, 보여 준 결과를 게임(Ads.cs)으로 보낸다. 모든 일은 화면 스레드에서 한다. */
public final class RewardAd {
    private static Activity activity;
    private static String unit = "", target = "";
    private static RewardedAd ad;
    private static boolean loading, want, earned;

    private RewardAd() {}

    public static void init(final Activity a, final String unitId, final String to) {
        activity = a; unit = unitId.isEmpty() ? fromManifest(a) : unitId; target = to;
        new Thread(() -> MobileAds.initialize(a, status -> a.runOnUiThread(RewardAd::load))).start();
    }

    /** 빌드할 때 적어 둔 광고 ID. 못 읽으면 구글 시험용 */
    private static String fromManifest(Activity a) {
        try {
            String v = a.getPackageManager().getApplicationInfo(a.getPackageName(), PackageManager.GET_META_DATA).metaData.getString("com.ohsang.play.haedamho.REWARD_AD");
            if (v != null && !v.isEmpty()) return v;
        } catch (Exception e) { /* 아래 시험용으로 */ }
        return "ca-app-pub-3940256099942544/5224354917";
    }

    public static void show() { activity.runOnUiThread(() -> { want = true; if (ad != null) open(); else load(); }); }

    public static void cancel() { activity.runOnUiThread(() -> want = false); }

    private static void load() {
        if (loading || ad != null) return;
        loading = true;
        RewardedAd.load(activity, unit, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
            @Override public void onAdLoaded(RewardedAd got) { loading = false; ad = got; send("ready"); if (want) open(); }
            @Override public void onAdFailedToLoad(LoadAdError e) { loading = false; ad = null; if (want) { want = false; send("none"); } }
        });
    }

    private static void open() {
        want = false; earned = false;
        final RewardedAd now = ad; ad = null;
        now.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { send(earned ? "done" : "skip"); load(); }
            @Override public void onAdFailedToShowFullScreenContent(AdError e) { send("none"); load(); }
        });
        send("shown");
        now.show(activity, reward -> earned = true);
    }

    private static void send(String value) { UnityPlayer.UnitySendMessage(target, "OnAd", value); }
}
