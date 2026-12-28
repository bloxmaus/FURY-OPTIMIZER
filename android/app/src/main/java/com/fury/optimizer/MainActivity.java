package com.fury.optimizer;

import android.app.Activity;
import android.os.Bundle;
import android.os.Build;
import android.os.StatFs;
import android.content.Intent;
import android.provider.Settings;
import android.graphics.Color;
import android.view.Gravity;
import android.view.ViewGroup;
import android.widget.*;

public class MainActivity extends Activity {
    int bg = Color.rgb(16,16,24), purple = Color.rgb(155,108,255), white = Color.WHITE;
    LinearLayout root;
    TextView info;
    void label(String text, int size, int color) {
        TextView t = new TextView(this); t.setText(text); t.setTextSize(size); t.setTextColor(color);
        t.setPadding(0, 12, 0, 12); root.addView(t);
    }
    Button button(String text, Runnable action) {
        Button b = new Button(this); b.setText(text); b.setTextColor(white); b.setBackgroundTintList(android.content.res.ColorStateList.valueOf(purple));
        root.addView(b, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));
        b.setOnClickListener(v -> action.run()); return b;
    }
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        getWindow().setStatusBarColor(bg); getWindow().setNavigationBarColor(bg);
        root = new LinearLayout(this); root.setOrientation(LinearLayout.VERTICAL); root.setPadding(24,24,24,24); root.setBackgroundColor(bg);
        ScrollView scroll = new ScrollView(this); scroll.addView(root); setContentView(scroll);
        label("FURY OPTIMIZER", 26, purple);
        label("ANDROID EDITION  •  SAFE DEVICE TOOLS", 11, 0xffaaa3bd);
        label("Device information", 19, white);
        StatFs fs = new StatFs(getFilesDir().getAbsolutePath());
        long free = fs.getAvailableBytes() / (1024L*1024L*1024L);
        label("Model: " + Build.MANUFACTURER + " " + Build.MODEL +
              "\nAndroid: " + Build.VERSION.RELEASE +
              "\nAvailable app-storage volume: about " + free + " GB", 14, white);
        label("Android limits", 19, white);
        label("Without root or special device-owner privileges, an ordinary app cannot safely change system scheduler, CPU/GPU clocks, RAM allocation or touch-driver latency. FURY will not pretend otherwise.", 14, 0xffc9c2d8);
        button("OPEN SYSTEM SETTINGS", () -> startActivity(new Intent(Settings.ACTION_SETTINGS)));
        button("OPEN APP SETTINGS", () -> startActivity(new Intent(Settings.ACTION_APPLICATION_SETTINGS)));
        button("BATTERY SETTINGS", () -> {
            try { startActivity(new Intent(Settings.ACTION_BATTERY_SAVER_SETTINGS)); }
            catch (Exception e) { startActivity(new Intent(Settings.ACTION_SETTINGS)); }
        });
        label("Coming next: optional PC companion connection over your trusted local Wi‑Fi network. No remote access is enabled in this starter build.", 13, 0xffaaa3bd);
    }
}
