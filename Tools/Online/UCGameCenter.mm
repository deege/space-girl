#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>
#include <atomic>

extern "C" UIViewController *UnityGetGLViewController(void);
static std::atomic<int> submitted(0);

@interface UCDashboard : NSObject <GKGameCenterControllerDelegate>
@end
@implementation UCDashboard
- (void)gameCenterViewControllerDidFinish:(GKGameCenterViewController *)controller
{
    [controller dismissViewControllerAnimated:YES completion:nil];
}
@end

extern "C" void UCLogin(void)
{
    GKLocalPlayer.localPlayer.authenticateHandler = ^(UIViewController *controller, NSError *error) {
        if (controller) dispatch_async(dispatch_get_main_queue(), ^{
            [UnityGetGLViewController() presentViewController:controller animated:YES completion:nil];
        });
    };
}

extern "C" char *UCPlayer(void)
{
    GKLocalPlayer *player = GKLocalPlayer.localPlayer;
    return player.isAuthenticated ? strdup(player.gamePlayerID.UTF8String) : nullptr;
}

extern "C" int UCResult(void) { return submitted.load(); }

extern "C" void UCSubmit(int token, const char *identifier, int points)
{
    GKLocalPlayer *player = GKLocalPlayer.localPlayer;
    submitted.store(token);
    void (^finish)(NSError *) = ^(NSError *error) {
        int expected = token;
        submitted.compare_exchange_strong(expected, error ? -token : 0);
    };
    if (!player.isAuthenticated) { submitted.store(-token); return; }
    NSString *key = [NSString stringWithUTF8String:identifier];
    if (points >= 0) {
        [GKLeaderboard submitScore:points context:0 player:player leaderboardIDs:@[key] completionHandler:finish];
    } else {
        GKAchievement *achievement = [[GKAchievement alloc] initWithIdentifier:key];
        achievement.percentComplete = 100;
        achievement.showsCompletionBanner = YES;
        [GKAchievement reportAchievements:@[achievement] withCompletionHandler:finish];
    }
}

extern "C" int UCOpen(const char *board)
{
    UIViewController *root = UnityGetGLViewController();
    if (!root || root.presentedViewController || !GKLocalPlayer.localPlayer.isAuthenticated) return 0;
    static UCDashboard *delegate = [UCDashboard new];
    GKGameCenterViewController *screen = board ?
        [[GKGameCenterViewController alloc] initWithLeaderboardID:[NSString stringWithUTF8String:board]
            playerScope:GKLeaderboardPlayerScopeGlobal timeScope:GKLeaderboardTimeScopeAllTime] :
        [[GKGameCenterViewController alloc] initWithState:GKGameCenterViewControllerStateAchievements];
    screen.gameCenterDelegate = delegate;
    [root presentViewController:screen animated:YES completion:nil];
    return 1;
}
