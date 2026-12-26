package com.kulmis.safariroll;

import android.app.AlarmManager;
import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.util.Log;

/** One friendly message when the daily reward is ready. After three messages without a visit it stops. */
public class DailyReminder extends BroadcastReceiver {
    private static final String TAG = "DailyReminder", CHANNEL = "daily_reward";
    private static final int ID = 7;
    private static final long DAY = 24L * 60 * 60 * 1000;
    /** Days between one message and the next. */
    private static final long[] WAIT = { 2 * DAY, 4 * DAY };

    /** Plans the first message and replaces an older plan. The time is in milliseconds since 1970. */
    public static void plan(Context c, long at, String title, String text, String channelName) {
        set(c, at, title, text, channelName, 0);
    }

    /** Forgets the plan and takes away a message that is still showing. */
    public static void cancel(Context c) {
        AlarmManager alarms = (AlarmManager) c.getSystemService(Context.ALARM_SERVICE);
        PendingIntent old = PendingIntent.getBroadcast(c, ID, new Intent(c, DailyReminder.class), PendingIntent.FLAG_NO_CREATE | PendingIntent.FLAG_IMMUTABLE);
        if (old != null) { alarms.cancel(old); old.cancel(); }
        ((NotificationManager) c.getSystemService(Context.NOTIFICATION_SERVICE)).cancel(ID);
        plan(c).edit().clear().apply();
    }

    /** The plan is also written down, because a phone forgets its alarms when it restarts. */
    private static SharedPreferences plan(Context c) { return c.getSharedPreferences(CHANNEL, Context.MODE_PRIVATE); }

    private static void set(Context c, long at, String title, String text, String channelName, int shown) {
        Intent i = new Intent(c, DailyReminder.class).putExtra("title", title).putExtra("text", text).putExtra("channel", channelName).putExtra("shown", shown);
        PendingIntent p = PendingIntent.getBroadcast(c, ID, i, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        // Not exact and does not wake the phone, so it needs no extra permission and costs no battery.
        ((AlarmManager) c.getSystemService(Context.ALARM_SERVICE)).set(AlarmManager.RTC, at, p);
        plan(c).edit().putLong("at", at).putString("title", title).putString("text", text).putString("channel", channelName).putInt("shown", shown).apply();
    }

    @Override
    public void onReceive(Context c, Intent i) {
        try {
            if (Intent.ACTION_BOOT_COMPLETED.equals(i.getAction())) {
                // The phone was restarted: plan the same message again. One that was missed comes a little later.
                SharedPreferences p = plan(c); long at = p.getLong("at", 0);
                if (at > 0) set(c, Math.max(at, System.currentTimeMillis() + 10 * 60 * 1000), p.getString("title", ""), p.getString("text", ""), p.getString("channel", ""), p.getInt("shown", 0));
                return;
            }
            String title = i.getStringExtra("title"), text = i.getStringExtra("text"), channelName = i.getStringExtra("channel");
            if (title == null || text == null || channelName == null) return;
            NotificationManager notes = (NotificationManager) c.getSystemService(Context.NOTIFICATION_SERVICE);
            notes.createNotificationChannel(new NotificationChannel(CHANNEL, channelName, NotificationManager.IMPORTANCE_DEFAULT));
            Intent open = c.getPackageManager().getLaunchIntentForPackage(c.getPackageName());
            if (open == null) return;
            int icon = c.getResources().getIdentifier("ic_reminder", "drawable", c.getPackageName());
            Notification n = new Notification.Builder(c, CHANNEL).setSmallIcon(icon != 0 ? icon : android.R.drawable.star_on).setColor(0xFF0A7A75)
                .setContentTitle(title).setContentText(text).setAutoCancel(true)
                .setContentIntent(PendingIntent.getActivity(c, ID, open, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE)).build();
            notes.notify(ID, n);
            int shown = i.getIntExtra("shown", 0);
            if (shown >= WAIT.length) plan(c).edit().clear().apply(); else set(c, System.currentTimeMillis() + WAIT[shown], title, text, channelName, shown + 1);
        } catch (RuntimeException e) {
            Log.w(TAG, "No reminder: " + e.getMessage());
        }
    }
}
