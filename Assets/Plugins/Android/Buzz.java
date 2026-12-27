package com.ohsang.play.haedamho;

import android.app.Activity;
import android.content.Context;
import android.media.AudioAttributes;
import android.os.VibrationEffect;
import android.os.Vibrator;

/** 진동. 번호는 Buzz.cs의 Feel과 같다. 시간은 쉬고, 울리고를 번갈아 적는다(밀리초). */
public final class Buzz {
    private static final long[][] TIME = {
        {0, 45, 75, 45, 75, 45},        // 입질
        {0, 30},                        // 걸림
        {0, 30, 90, 60},                // 잡음
        {0, 30, 90, 60, 120, 60, 80, 90}, // 귀한 물고기
        {0, 45, 55, 45, 55, 45, 130, 140}, // 대성공
        {0, 30, 90, 60},                // 성공
        {0, 60, 130, 35},               // 실패
        {0, 50, 60, 50, 60, 120},       // 단계 하락
        {0, 30, 130, 750},              // 대어: 걸림 뒤에 길게
    };
    private static final int[] POWER = {255, 160, 190, 230, 255, 190, 140, 200, 255};

    private Buzz() {}

    public static void play(Activity a, int kind) {
        if (kind < 0 || kind >= TIME.length) return;
        Vibrator v = (Vibrator) a.getSystemService(Context.VIBRATOR_SERVICE);
        if (v == null || !v.hasVibrator()) return;
        int[] power = new int[TIME[kind].length];
        for (int i = 1; i < power.length; i += 2) power[i] = POWER[kind];
        AudioAttributes game = new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME).build();
        v.vibrate(VibrationEffect.createWaveform(TIME[kind], power, -1), game);
    }
}
