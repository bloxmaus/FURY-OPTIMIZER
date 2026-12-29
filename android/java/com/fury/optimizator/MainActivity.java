package com.fury.optimizator;

import android.app.Activity;
import android.app.AlertDialog;
import android.app.NotificationManager;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.ContentResolver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.BatteryManager;
import android.os.Build;
import android.os.Bundle;
import android.os.PowerManager;
import android.provider.Settings;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Display;
import android.view.Gravity;
import android.view.View;
import android.view.WindowManager;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;

public class MainActivity extends Activity {

    private static final int C_BG = 0xFF07090D, C_PANEL = 0xFF0E1117, C_PANEL2 = 0xFF141923;
    private static final int C_BORDER = 0xFF1E2633, C_TEXT = 0xFFF2F5FA, C_MUTED = 0xFF8A94A6;
    private static final int C_ACCENT = 0xFFFF5A1F, C_ACCENT2 = 0xFFFF9E2E;
    private static final int C_GOOD = 0xFF35D07F, C_WARN = 0xFFFFC24B, C_BAD = 0xFFFF4D5E;

    private static final String PREFS = "fury";
    private static final String CMD = "adb shell pm grant com.fury.optimizator android.permission.WRITE_SECURE_SETTINGS";

    private TextView statusPill, tvDevice, tvAndroid, tvSoc, tvRam, tvBattery, tvScreen, tvLog;
    private final StringBuilder logBuf = new StringBuilder();

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        getWindow().setStatusBarColor(C_BG);
        getWindow().setNavigationBarColor(C_BG);
        if (Build.VERSION.SDK_INT >= 27) {
            getWindow().setNavigationBarColor(C_BG);
        }

        ScrollView scroll = new ScrollView(this);
        scroll.setBackgroundColor(C_BG);
        scroll.setFillViewport(true);
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(16), dp(16), dp(16), dp(28));
        scroll.addView(root);
        setContentView(scroll);

        buildUi(root);
        log("FURY OPTIMIZATOR запущен · Android " + Build.VERSION.RELEASE);
        refresh();
    }

    @Override
    protected void onResume() {
        super.onResume();
        refresh();
    }

    // =====================================================================
    //  UI helpers
    // =====================================================================
    private int dp(float v) {
        return Math.round(v * getResources().getDisplayMetrics().density);
    }

    private TextView tv(String text, float sp, int color, int style) {
        TextView t = new TextView(this);
        t.setText(text);
        t.setTextSize(TypedValue.COMPLEX_UNIT_SP, sp);
        t.setTextColor(color);
        t.setTypeface(Typeface.create("sans-serif", style));
        t.setLineSpacing(0f, 1.12f);
        return t;
    }

    private GradientDrawable gd(int fill, float radiusDp) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(fill);
        g.setCornerRadius(dp(radiusDp));
        return g;
    }

    private GradientDrawable gds(int fill, int strokeColor, float radiusDp) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(fill);
        g.setCornerRadius(dp(radiusDp));
        g.setStroke(dp(1), strokeColor);
        return g;
    }

    private GradientDrawable gdg(int[] colors, float radiusDp) {
        GradientDrawable g = new GradientDrawable(GradientDrawable.Orientation.LEFT_RIGHT, colors);
        g.setCornerRadius(dp(radiusDp));
        return g;
    }

    private LinearLayout card(LinearLayout parent, int topMarginDp) {
        LinearLayout c = new LinearLayout(this);
        c.setOrientation(LinearLayout.VERTICAL);
        c.setBackground(gds(C_PANEL, C_BORDER, 16));
        c.setPadding(dp(14), dp(14), dp(14), dp(14));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT);
        lp.topMargin = dp(topMarginDp);
        parent.addView(c, lp);
        return c;
    }

    private TextView sectionTitle(LinearLayout parent, String text) {
        TextView t = tv(text, 11f, C_ACCENT2, Typeface.BOLD);
        t.setLetterSpacing(0.06f);
        parent.addView(t);
        return t;
    }

    private Button button(String text, int bgFill, int strokeColor, int textColor, float radiusDp, boolean gradient) {
        Button b = new Button(this);
        b.setText(text);
        b.setAllCaps(false);
        b.setTextSize(TypedValue.COMPLEX_UNIT_SP, 14f);
        b.setTextColor(textColor);
        b.setTypeface(Typeface.create("sans-serif-medium", Typeface.BOLD));
        b.setStateListAnimator(null);
        b.setMinHeight(0);
        b.setMinimumHeight(0);
        b.setMinimumWidth(0);
        b.setPadding(dp(12), 0, dp(12), 0);
        b.setGravity(Gravity.CENTER);
        b.setElevation(0);
        if (gradient) {
            b.setBackground(gdg(new int[]{C_ACCENT2, C_ACCENT}, radiusDp));
        } else {
            b.setBackground(gds(bgFill, strokeColor, radiusDp));
        }
        return b;
    }

    private LinearLayout.LayoutParams lp(int w, int h, int topDp) {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(w, h);
        p.topMargin = dp(topDp);
        return p;
    }

    private TextView addRow(LinearLayout parent, String label, String value) {
        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        TextView l = tv(label, 10.5f, C_MUTED, Typeface.BOLD);
        l.setLetterSpacing(0.04f);
        row.addView(l, new LinearLayout.LayoutParams(dp(94), LinearLayout.LayoutParams.WRAP_CONTENT));
        TextView v = tv(value, 13f, C_TEXT, Typeface.BOLD);
        v.setTypeface(Typeface.create("sans-serif-medium", Typeface.BOLD));
        row.addView(v, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f));
        parent.addView(row, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 6));
        return v;
    }

    private LinearLayout.LayoutParams weight() {
        return new LinearLayout.LayoutParams(0, dp(46), 1f);
    }

    // =====================================================================
    //  UI build
    // =====================================================================
    private void buildUi(LinearLayout root) {
        // ---------- header ----------
        LinearLayout header = new LinearLayout(this);
        header.setOrientation(LinearLayout.HORIZONTAL);
        header.setGravity(Gravity.CENTER_VERTICAL);

        TextView logo = tv("⚡", 22f, Color.WHITE, Typeface.BOLD);
        logo.setGravity(Gravity.CENTER);
        logo.setBackground(gdg(new int[]{C_ACCENT2, C_ACCENT}, 12));
        header.addView(logo, new LinearLayout.LayoutParams(dp(46), dp(46)));

        LinearLayout titles = new LinearLayout(this);
        titles.setOrientation(LinearLayout.VERTICAL);
        LinearLayout.LayoutParams tlp = new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f);
        tlp.leftMargin = dp(10);
        TextView t1 = tv("FURY", 22f, C_TEXT, Typeface.BOLD);
        t1.setTypeface(Typeface.create("sans-serif-condensed", Typeface.BOLD));
        TextView t2 = tv("O P T I M I Z A T O R", 9.5f, C_ACCENT2, Typeface.BOLD);
        t2.setLetterSpacing(0.08f);
        titles.addView(t1);
        titles.addView(t2);
        header.addView(titles, tlp);

        statusPill = tv("● ПРОВЕРКА…", 10f, C_WARN, Typeface.BOLD);
        statusPill.setPadding(dp(10), dp(7), dp(10), dp(7));
        statusPill.setBackground(gds(0xFF2A2312, 0xFF5A4A1E, 18));
        statusPill.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { showAdbDialog(); }
        });
        header.addView(statusPill);
        root.addView(header);

        // ---------- device card ----------
        LinearLayout devCard = card(root, 16);
        sectionTitle(devCard, "УСТРОЙСТВО");
        tvDevice = addRow(devCard, "Модель", "…");
        tvAndroid = addRow(devCard, "Android", "…");
        tvSoc = addRow(devCard, "Процессор", "…");
        tvRam = addRow(devCard, "Память", "…");
        tvBattery = addRow(devCard, "Батарея", "…");
        tvScreen = addRow(devCard, "Экран", "…");

        // ---------- boost card ----------
        LinearLayout boostCard = card(root, 12);
        boostCard.setBackground(gds(C_PANEL, 0xFF5A301C, 16));
        TextView bt = tv("FURY BOOST", 19f, C_TEXT, Typeface.BOLD);
        bt.setTypeface(Typeface.create("sans-serif-condensed", Typeface.BOLD));
        boostCard.addView(bt);
        TextView bs = tv("Три уровня: МИНИ — анимации 0.5× · СРЕДНЯЯ — плюс максимальная частота экрана · МАКСИМУМ — плюс «Не беспокоить». Всё обратимо кнопкой «Откат».", 12f, C_MUTED, Typeface.NORMAL);
        boostCard.addView(bs, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 4));

        TextView lvlLabel = tv("УРОВЕНЬ ОПТИМИЗАЦИИ", 10f, C_MUTED, Typeface.BOLD);
        lvlLabel.setLetterSpacing(0.05f);
        boostCard.addView(lvlLabel, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 14));

        LinearLayout lvlRow = new LinearLayout(this);
        lvlRow.setOrientation(LinearLayout.HORIZONTAL);
        Button btnMin = button("МИНИ", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        btnMin.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { doBoost(1); }
        });
        Button btnMid = button("СРЕДНЯЯ", 0xFF32240F, 0xFF7A5A22, C_WARN, 12, false);
        btnMid.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { doBoost(2); }
        });
        Button btnMax = button("⚡ МАКСИМУМ", C_ACCENT, 0, Color.WHITE, 12, true);
        btnMax.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { doBoost(3); }
        });
        LinearLayout.LayoutParams l1 = weight(); l1.rightMargin = dp(4);
        LinearLayout.LayoutParams l2 = weight(); l2.leftMargin = dp(4); l2.rightMargin = dp(4);
        LinearLayout.LayoutParams l3 = weight(); l3.leftMargin = dp(4);
        lvlRow.addView(btnMin, l1);
        lvlRow.addView(btnMid, l2);
        lvlRow.addView(btnMax, l3);
        boostCard.addView(lvlRow, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 8));

        LinearLayout btnRow = new LinearLayout(this);
        btnRow.setOrientation(LinearLayout.HORIZONTAL);
        Button btnRevert = button("↺  ОТКАТ", 0xFF2E161B, 0xFF6E2A34, 0xFFFF7884, 12, false);
        btnRevert.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { doRevert(); }
        });
        Button btnDnd = button("НЕ БЕСПОКОИТЬ", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        btnDnd.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { toggleDnd(); }
        });
        LinearLayout.LayoutParams r1 = weight();
        r1.rightMargin = dp(5);
        LinearLayout.LayoutParams r2 = weight();
        r2.leftMargin = dp(5);
        btnRow.addView(btnRevert, r1);
        btnRow.addView(btnDnd, r2);
        boostCard.addView(btnRow, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 8));

        // ---------- ADB card ----------
        LinearLayout adbCard = card(root, 12);
        sectionTitle(adbCard, "ADB-ДОСТУП — ОДИН РАЗ");
        TextView adbHint = tv("Android разрешает менять частоту экрана и анимации только с этим доступом. Root не нужен. Подключите телефон к ПК с ADB и выполните команду:", 12f, C_MUTED, Typeface.NORMAL);
        adbCard.addView(adbHint, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 6));

        TextView cmdView = tv(CMD, 11.5f, 0xFFD7DEEA, Typeface.NORMAL);
        cmdView.setTypeface(Typeface.MONOSPACE);
        cmdView.setBackground(gd(C_PANEL2, 10));
        cmdView.setPadding(dp(10), dp(10), dp(10), dp(10));
        cmdView.setTextIsSelectable(true);
        adbCard.addView(cmdView, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 8));

        LinearLayout adbRow = new LinearLayout(this);
        adbRow.setOrientation(LinearLayout.HORIZONTAL);
        Button btnCopy = button("КОПИРОВАТЬ", 0xFF2A1C12, 0xFF7A4420, C_ACCENT2, 12, false);
        btnCopy.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) {
                try {
                    ClipboardManager cm = (ClipboardManager) getSystemService(Context.CLIPBOARD_SERVICE);
                    cm.setPrimaryClip(ClipData.newPlainText("FURY ADB", CMD));
                    log("Команда ADB скопирована в буфер обмена");
                    toast("Команда скопирована");
                } catch (Throwable t) { log("Буфер обмена недоступен"); }
            }
        });
        Button btnCheck = button("Я ВЫПОЛНИЛ — ПРОВЕРИТЬ", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        btnCheck.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) {
                refresh();
                boolean ok = hasSecure();
                log(ok ? "ADB-доступ получен — FURY BOOST полностью активен" : "ADB-доступ пока не выдан");
                toast(ok ? "ADB-доступ выдан!" : "Доступа пока нет");
            }
        });
        LinearLayout.LayoutParams c1 = weight(); c1.rightMargin = dp(5);
        LinearLayout.LayoutParams c2 = weight(); c2.leftMargin = dp(5);
        c2.width = 0;
        adbRow.addView(btnCopy, c1);
        adbRow.addView(btnCheck, c2);
        adbCard.addView(adbRow, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 10));

        // ---------- quick actions ----------
        LinearLayout quickCard = card(root, 12);
        sectionTitle(quickCard, "БЫСТРЫЙ ДОСТУП К НАСТРОЙКАМ");
        Button q1 = button("НАСТРОЙКИ РАЗРАБОТЧИКА", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        q1.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { openSettings(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS); }
        });
        Button q2 = button("БАТАРЕЯ И ЭНЕРГОСБЕРЕЖЕНИЕ", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        q2.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { openSettings(Settings.ACTION_BATTERY_SAVER_SETTINGS); }
        });
        Button q3 = button("ЭКРАН И ЧАСТОТА ОБНОВЛЕНИЯ", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        q3.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { openSettings(Settings.ACTION_DISPLAY_SETTINGS); }
        });
        Button q4 = button("ДОСТУП К «НЕ БЕСПОКОИТЬ»", C_PANEL2, C_BORDER, C_TEXT, 12, false);
        q4.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { openSettings(Settings.ACTION_NOTIFICATION_POLICY_ACCESS_SETTINGS); }
        });
        quickCard.addView(q1, lp(LinearLayout.LayoutParams.MATCH_PARENT, dp(44), 10));
        quickCard.addView(q2, lp(LinearLayout.LayoutParams.MATCH_PARENT, dp(44), 8));
        quickCard.addView(q3, lp(LinearLayout.LayoutParams.MATCH_PARENT, dp(44), 8));
        quickCard.addView(q4, lp(LinearLayout.LayoutParams.MATCH_PARENT, dp(44), 8));

        // ---------- honest info ----------
        LinearLayout infoCard = card(root, 12);
        sectionTitle(infoCard, "КАК ЭТО РАБОТАЕТ — БЕЗ СКАЗОК");
        TextView info = tv("• Анимации 0.5× — меню и переходы ощущаются вдвое быстрее.\n• Частота обновления: экран закрепляется на максимальных Гц (peak/min refresh rate) — плавнее картинка и ниже задержка ввода.\n• «Не беспокоить» — уведомления не будят экран и не отвлекают.\n• Для игр дополнительно включите игровой режим / производительность в настройках устройства и отключите энергосбережение для игры.\n\nAndroid не даёт обычному приложению без root вмешиваться в чужие игры и «дорисовывать» FPS. FURY меняет только то, что разрешено системой, — и честно возвращает всё назад.", 12f, C_MUTED, Typeface.NORMAL);
        infoCard.addView(info, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 6));

        // ---------- log ----------
        LinearLayout logCard = card(root, 12);
        sectionTitle(logCard, "ЖУРНАЛ");
        tvLog = tv("", 11f, 0xFFB9C3D3, Typeface.NORMAL);
        tvLog.setTypeface(Typeface.MONOSPACE);
        tvLog.setTextIsSelectable(true);
        logCard.addView(tvLog, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 6));

        TextView footer = tv("FURY OPTIMIZATOR 1.1.0 · без root · без рекламы · без доступа в интернет", 10.5f, 0xFF5E6878, Typeface.BOLD);
        footer.setGravity(Gravity.CENTER);
        root.addView(footer, lp(LinearLayout.LayoutParams.MATCH_PARENT, LinearLayout.LayoutParams.WRAP_CONTENT, 18));
    }

    // =====================================================================
    //  Device info / state
    // =====================================================================
    private boolean hasSecure() {
        return checkSelfPermission("android.permission.WRITE_SECURE_SETTINGS") == PackageManager.PERMISSION_GRANTED;
    }

    private Display getDisplaySafe() {
        if (Build.VERSION.SDK_INT >= 30) return getDisplay();
        return getWindowManager().getDefaultDisplay();
    }

    private float maxRefreshRate() {
        float max = 60f;
        try {
            Display d = getDisplaySafe();
            if (d != null) {
                for (Display.Mode m : d.getSupportedModes()) {
                    if (m.getRefreshRate() > max) max = m.getRefreshRate();
                }
            }
        } catch (Throwable ignore) { }
        return max;
    }

    private static String fmtHz(float hz) {
        if (Math.abs(hz - Math.round(hz)) < 0.05f) return String.valueOf(Math.round(hz));
        return String.format(Locale.US, "%.1f", hz);
    }

    private void refresh() {
        boolean secure = hasSecure();
        if (statusPill != null) {
            statusPill.setText(secure ? "● ADB-ДОСТУП ВЫДАН" : "● НЕТ ADB-ДОСТУПА");
            statusPill.setTextColor(secure ? C_GOOD : C_WARN);
            statusPill.setBackground(gds(secure ? 0xFF122016 : 0xFF2A2312, secure ? 0xFF1F4A33 : 0xFF5A4A1E, 18));
        }
        try {
            tvDevice.setText(cap(Build.MANUFACTURER) + " " + Build.MODEL);
            tvAndroid.setText("Android " + Build.VERSION.RELEASE + " (API " + Build.VERSION.SDK_INT + ")");
            String soc;
            if (Build.VERSION.SDK_INT >= 31) {
                soc = Build.SOC_MANUFACTURER + " " + Build.SOC_MODEL;
            } else {
                soc = Build.HARDWARE;
            }
            tvSoc.setText(soc);

            android.app.ActivityManager am = (android.app.ActivityManager) getSystemService(Context.ACTIVITY_SERVICE);
            android.app.ActivityManager.MemoryInfo mi = new android.app.ActivityManager.MemoryInfo();
            am.getMemoryInfo(mi);
            double gb = 1024.0 * 1024.0 * 1024.0;
            tvRam.setText(String.format(Locale.US, "%.1f ГБ свободно из %.1f ГБ", mi.availMem / gb, mi.totalMem / gb));

            Intent bi = registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
            int level = 0, scale = 100, temp = 0;
            if (bi != null) {
                level = bi.getIntExtra(BatteryManager.EXTRA_LEVEL, 0);
                scale = bi.getIntExtra(BatteryManager.EXTRA_SCALE, 100);
                temp = bi.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, 0);
            }
            int pct = scale > 0 ? Math.round(level * 100f / scale) : 0;
            PowerManager pm = (PowerManager) getSystemService(Context.POWER_SERVICE);
            String bat = pct + "% · " + String.format(Locale.US, "%.1f°C", temp / 10f) + (pm.isPowerSaveMode() ? " · ЭКОНОМИЯ ВКЛ" : " · экономия выкл");
            tvBattery.setText(bat);
            tvBattery.setTextColor(temp / 10f >= 42f ? C_BAD : C_TEXT);

            Display d = getDisplaySafe();
            float cur = d != null ? d.getRefreshRate() : 0f;
            float max = maxRefreshRate();
            String res = "";
            try {
                Display.Mode m = d != null ? d.getMode() : null;
                if (m != null) res = " · " + m.getPhysicalWidth() + "×" + m.getPhysicalHeight();
            } catch (Throwable ignore) { }
            tvScreen.setText(fmtHz(max) + " Гц макс · сейчас " + fmtHz(cur) + " Гц" + res);
            tvScreen.setTextColor(max >= 90f ? C_ACCENT2 : C_TEXT);
        } catch (Throwable t) {
            log("Ошибка чтения данных устройства: " + t.getMessage());
        }
    }

    private static String cap(String s) {
        if (s == null || s.isEmpty()) return "";
        return Character.toUpperCase(s.charAt(0)) + s.substring(1).toLowerCase();
    }

    // =====================================================================
    //  Actions
    // =====================================================================
    private static final String[] ANIM = {
            Settings.Global.WINDOW_ANIMATION_SCALE,
            Settings.Global.TRANSITION_ANIMATION_SCALE,
            Settings.Global.ANIMATOR_DURATION_SCALE,
    };

    /** level: 1 = МИНИ (анимации), 2 = СРЕДНЯЯ (+ максимальная частота экрана), 3 = МАКСИМУМ (+ «Не беспокоить»). */
    private void doBoost(int level) {
        String levelName = level >= 3 ? "МАКСИМУМ" : level == 2 ? "СРЕДНЯЯ" : "МИНИ";
        boolean secure = hasSecure();
        SharedPreferences sp = getSharedPreferences(PREFS, MODE_PRIVATE);
        log("▶ FURY BOOST · уровень " + levelName);
        if (secure) {
            ContentResolver cr = getContentResolver();
            try {
                if (!sp.getBoolean("backup_saved", false)) {
                    SharedPreferences.Editor ed = sp.edit();
                    for (String k : ANIM) ed.putFloat("orig_" + k, Settings.Global.getFloat(cr, k, 1f));
                    ed.putString("orig_peak", Settings.System.getString(cr, "peak_refresh_rate"));
                    ed.putString("orig_min", Settings.System.getString(cr, "min_refresh_rate"));
                    ed.putBoolean("backup_saved", true);
                    ed.apply();
                }
                for (String k : ANIM) Settings.Global.putFloat(cr, k, 0.5f);
                log("Анимации: 0.5× (окна, переходы, аниматор)");
            } catch (Throwable t) {
                log("Не удалось изменить анимации: " + t.getMessage());
            }
            if (level >= 2) {
                float hz = maxRefreshRate();
                try {
                    boolean p = Settings.System.putFloat(cr, "peak_refresh_rate", hz);
                    boolean m = Settings.System.putFloat(cr, "min_refresh_rate", hz);
                    log("Экран: закреплено " + fmtHz(hz) + " Гц (peak " + (p ? "ok" : "нет") + ", min " + (m ? "ok" : "нет") + ")");
                } catch (Throwable t) {
                    log("Частота экрана: " + t.getMessage());
                }
            } else {
                log("Частота экрана: без изменений на уровне МИНИ");
            }
        } else {
            log("Нет ADB-доступа: анимации и частота экрана не изменены");
        }

        if (level >= 3) {
            try {
                NotificationManager nm = (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
                if (nm.isNotificationPolicyAccessGranted()) {
                    nm.setInterruptionFilter(NotificationManager.INTERRUPTION_FILTER_PRIORITY);
                    log("«Не беспокоить» включён (только избранные)");
                } else {
                    log("«Не беспокоить»: нет доступа — откройте «Доступ к Не беспокоить»");
                }
            } catch (Throwable t) {
                log("DND: " + t.getMessage());
            }
        } else {
            log("«Не беспокоить»: не трогаю на этом уровне");
        }

        refresh();
        if (!secure) showAdbDialog();
        else toast("FURY BOOST применён: " + levelName);
    }

    private void doRevert() {
        SharedPreferences sp = getSharedPreferences(PREFS, MODE_PRIVATE);
        if (!sp.getBoolean("backup_saved", false)) {
            log("Откат: резервная копия пуста");
            toast("Откатывать нечего");
            return;
        }
        boolean secure = hasSecure();
        boolean ok = false;
        if (secure) {
            ContentResolver cr = getContentResolver();
            try {
                for (String k : ANIM) Settings.Global.putFloat(cr, k, sp.getFloat("orig_" + k, 1f));
                Settings.System.putString(cr, "peak_refresh_rate", sp.getString("orig_peak", null));
                Settings.System.putString(cr, "min_refresh_rate", sp.getString("orig_min", null));
                log("Исходные анимации и частота экрана восстановлены");
                ok = true;
            } catch (Throwable t) {
                log("Ошибка отката: " + t.getMessage());
            }
        } else {
            log("Нет ADB-доступа — системные параметры не вернуть");
        }

        if (ok) {
            SharedPreferences.Editor ed = sp.edit();
            ed.remove("backup_saved").remove("orig_peak").remove("orig_min");
            for (String k : ANIM) ed.remove("orig_" + k);
            ed.apply();
        }

        try {
            NotificationManager nm = (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm.isNotificationPolicyAccessGranted() && nm.getCurrentInterruptionFilter() != NotificationManager.INTERRUPTION_FILTER_ALL) {
                nm.setInterruptionFilter(NotificationManager.INTERRUPTION_FILTER_ALL);
                log("«Не беспокоить» выключен");
            }
        } catch (Throwable ignore) { }

        refresh();
        if (ok) toast("Откат выполнен");
    }

    private void toggleDnd() {
        try {
            NotificationManager nm = (NotificationManager) getSystemService(Context.NOTIFICATION_SERVICE);
            if (!nm.isNotificationPolicyAccessGranted()) {
                log("Нужно разрешение «Доступ к Не беспокоить» — открываю настройки");
                openSettings(Settings.ACTION_NOTIFICATION_POLICY_ACCESS_SETTINGS);
                return;
            }
            boolean dndOn = nm.getCurrentInterruptionFilter() != NotificationManager.INTERRUPTION_FILTER_ALL;
            nm.setInterruptionFilter(dndOn ? NotificationManager.INTERRUPTION_FILTER_ALL : NotificationManager.INTERRUPTION_FILTER_PRIORITY);
            log(dndOn ? "«Не беспокоить» выключен" : "«Не беспокоить» включён (только избранные)");
            toast(dndOn ? "Не беспокоить: выкл" : "Не беспокоить: вкл");
        } catch (Throwable t) {
            log("DND: " + t.getMessage());
        }
    }

    private void openSettings(String action) {
        try {
            startActivity(new Intent(action));
        } catch (Throwable t) {
            try {
                startActivity(new Intent(Settings.ACTION_SETTINGS));
            } catch (Throwable ignore) {
                toast("Раздел настроек недоступен на этом устройстве");
            }
        }
    }

    private void showAdbDialog() {
        if (isFinishing()) return;
        String msg = "1. Включите «Параметры разработчика» → «Отладка по USB».\n"
                + "2. Подключите телефон к ПК, где установлен ADB.\n"
                + "3. Выполните команду:\n\n"
                + CMD + "\n\n"
                + "Доступ сохранится до удаления приложения. Root не нужен.\n\n"
                + "Для режима «Не беспокоить» отдельно выдайте FURY доступ в разделе «Доступ к Не беспокоить».";
        new AlertDialog.Builder(this)
                .setTitle("ADB-доступ (одноразово)")
                .setMessage(msg)
                .setPositiveButton("КОПИРОВАТЬ", new android.content.DialogInterface.OnClickListener() {
                    @Override public void onClick(android.content.DialogInterface d, int w) {
                        try {
                            ClipboardManager cm = (ClipboardManager) getSystemService(Context.CLIPBOARD_SERVICE);
                            cm.setPrimaryClip(ClipData.newPlainText("FURY ADB", CMD));
                            toast("Команда скопирована");
                        } catch (Throwable ignore) { }
                    }
                })
                .setNeutralButton("ПРОВЕРИТЬ", new android.content.DialogInterface.OnClickListener() {
                    @Override public void onClick(android.content.DialogInterface d, int w) {
                        refresh();
                        toast(hasSecure() ? "ADB-доступ выдан!" : "Доступа пока нет");
                    }
                })
                .setNegativeButton("ЗАКРЫТЬ", null)
                .show();
    }

    // =====================================================================
    //  Log
    // =====================================================================
    private void log(String s) {
        String t = new SimpleDateFormat("HH:mm:ss", Locale.US).format(new Date());
        logBuf.append("[").append(t).append("] ").append(s).append("\n");
        if (logBuf.length() > 5000) logBuf.delete(0, logBuf.length() - 3500);
        if (tvLog != null) tvLog.setText(logBuf.toString());
    }

    private void toast(String s) {
        try {
            Toast.makeText(this, s, Toast.LENGTH_SHORT).show();
        } catch (Throwable ignore) { }
    }
}
