package com.deege.ultravioletchrome.online;

import android.app.Activity;
import android.content.Intent;
import com.google.android.gms.games.PlayGames;
import com.google.android.gms.games.PlayGamesSdk;
import com.google.android.gms.tasks.Task;
import java.util.concurrent.atomic.AtomicInteger;

/** Called via Unity JNI. Tasks complete on the Android UI thread. */
public final class PlayRecords {
    private static volatile String player = "";
    private static final AtomicInteger submission = new AtomicInteger();
    private static final AtomicInteger screen = new AtomicInteger();

    public static String player() { return player; }
    public static int result() { return submission.get(); }
    public static int view() { return screen.get(); }

    public static void initialize(Activity activity) {
        activity.runOnUiThread(() -> PlayGamesSdk.initialize(activity.getApplicationContext()));
    }

    // The v2 provider starts automatic sign-in. Ask explicitly only after a button press.
    public static void login(Activity activity) {
        activity.runOnUiThread(() -> PlayGames.getGamesSignInClient(activity).isAuthenticated()
            .addOnCompleteListener(auth -> {
                if (!auth.isSuccessful() || !auth.getResult().isAuthenticated()) { player = ""; return; }
                PlayGames.getPlayersClient(activity).getCurrentPlayer().addOnCompleteListener(user ->
                    player = user.isSuccessful() ? user.getResult().getPlayerId() : "");
            }));
    }

    public static void submit(Activity activity, int token, String expected, String id, int points) {
        submission.set(token);
        activity.runOnUiThread(() -> PlayGames.getPlayersClient(activity).getCurrentPlayer()
            .addOnCompleteListener(user -> {
                if (submission.get() != token) return;
                player = user.isSuccessful() ? user.getResult().getPlayerId() : "";
                if (expected.isEmpty() || !expected.equals(player)) {
                    submission.compareAndSet(token, -token);
                    return;
                }
                Task<?> request = points < 0 ?
                    PlayGames.getAchievementsClient(activity).unlockImmediate(id) :
                    PlayGames.getLeaderboardsClient(activity).submitScoreImmediate(id, points);
                request.addOnCompleteListener(done ->
                    submission.compareAndSet(token, done.isSuccessful() ? 0 : -token));
            }));
    }

    public static void open(Activity activity, int token, String board) {
        screen.set(token);
        activity.runOnUiThread(() -> {
            if (!player.isEmpty()) { show(activity, token, board); return; }
            PlayGames.getGamesSignInClient(activity).signIn().addOnCompleteListener(auth -> {
                if (!auth.isSuccessful() || !auth.getResult().isAuthenticated()) {
                    screen.compareAndSet(token, -token);
                    return;
                }
                login(activity);
                show(activity, token, board);
            });
        });
    }

    private static void show(Activity activity, int token, String board) {
        Task<Intent> intent = board.isEmpty() ?
            PlayGames.getAchievementsClient(activity).getAchievementsIntent() :
            PlayGames.getLeaderboardsClient(activity).getLeaderboardIntent(board);
        intent.addOnCompleteListener(done -> {
            if (screen.get() != token) return;
            try {
                if (done.isSuccessful() && !activity.isFinishing() && !activity.isDestroyed()) {
                    activity.startActivityForResult(done.getResult(), 7901);
                    screen.compareAndSet(token, 0);
                    return;
                }
            } catch (RuntimeException unavailable) { player = ""; }
            screen.compareAndSet(token, -token);
        });
    }
}
