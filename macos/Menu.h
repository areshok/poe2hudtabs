#import <WebKit/WebKit.h>
static NSTask *backend;
static NSURL *settingsURL;
static NSStatusItem *statusItem;
static WKWebView *engine;
static double confirmed;
static BOOL testing;
#include "Updates.h"
@interface HUDMenu : NSObject<WKNavigationDelegate,SCContentSharingPickerObserver>
@end
static HUDMenu *controller;
@implementation HUDMenu
-(void)pickGame:(id)sender {
 SCContentSharingPicker *picker=SCContentSharingPicker.sharedPicker;
 SCContentSharingPickerConfiguration *cfg=[SCContentSharingPickerConfiguration new];
 cfg.allowedPickerModes=SCContentSharingPickerModeSingleWindow;
 picker.defaultConfiguration=cfg;
 picker.active=YES;
 [picker presentPickerUsingContentStyle:SCShareableContentStyleWindow];
}
-(void)contentSharingPicker:(SCContentSharingPicker *)picker didCancelForStream:(SCStream *)stream {}
-(void)contentSharingPickerStartDidFailWithError:(NSError *)error {
 dispatch_async(dispatch_get_main_queue(),^{[[NSAlert alertWithError:error] runModal];});
}
-(void)contentSharingPicker:(SCContentSharingPicker *)picker didUpdateWithFilter:(SCContentFilter *)filter forStream:(SCStream *)stream {
 dispatch_async(dispatch_get_main_queue(),^{
  if(@available(macOS 15.2,*)){
   SCWindow *window=filter.includedWindows.firstObject;
   if(!window||!gameProcess(window.owningApplication.processID)){
    NSAlert *alert=[NSAlert new];alert.messageText=@"Выберите окно Path of Exile 2";[alert runModal];return;
   }
   [self source:nil];
   pickedWindow=filter;pickedID=window.windowID;
   video=[HUDVideo new];[video start:filter bounds:window.frame];
  }
 });
}
-(void)permissions:(id)sender {

 [NSWorkspace.sharedWorkspace openURL:[NSURL URLWithString:@"x-apple.systempreferences:com.apple.preference.security?Privacy_ScreenCapture"]];
}
-(void)editWindowTitle:(id)sender {
 NSAlert *alert=[NSAlert new];
 alert.messageText=@"Заголовок окна игры";
 alert.informativeText=@"Введите точный заголовок окна. Пустое поле вернёт Path of Exile 2. Сохранение включит автоопределение.";
 NSTextField *field=[[NSTextField alloc]initWithFrame:NSMakeRect(0,0,320,26)];
 field.stringValue=windowTitle();alert.accessoryView=field;
 [alert addButtonWithTitle:@"Сохранить"];[alert addButtonWithTitle:@"Отмена"];
 [NSApp activateIgnoringOtherApps:YES];
 alert.window.initialFirstResponder=field;
 if([alert runModal]!=NSAlertFirstButtonReturn)return;
 [NSUserDefaults.standardUserDefaults setObject:[field.stringValue stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet] forKey:@"PoE2WindowTitle"];
 [self source:nil];
}
-(void)source:(NSMenuItem *)item {
 gameOwner=0;
 [video stop];video=nil;captureDenied=NO;
 pickedWindow=nil;pickedID=0;
 selectedDisplay=[item.representedObject unsignedIntValue];
 [NSUserDefaults.standardUserDefaults setInteger:selectedDisplay forKey:@"displayID"];
 captureGeneration++;gameBounds=NSZeroRect;hud=wantsPanel=NO;muted=NO;syncHUD();
 captureStatus=@"Поиск…";
 puts("resume");fflush(stdout);
}
-(void)checkNow:(id)sender {checkUpdates(YES);}
-(void)automaticUpdates:(id)sender {
 [NSUserDefaults.standardUserDefaults setBool:autoUpdates() forKey:@"disableAutoUpdates"];
}
-(void)settings:(id)sender {if(settingsURL)[NSWorkspace.sharedWorkspace openURL:settingsURL];}
-(void)toggleHUD:(id)sender {muted=!muted;syncHUD();report();}
-(void)scan:(id)sender {puts("refresh");fflush(stdout);}
-(void)rates:(id)sender {puts("rates");fflush(stdout);}
-(void)webViewWebContentProcessDidTerminate:(WKWebView *)webView {[webView reload];}
-(void)show:(NSStatusBarButton *)button {
 NSMenu *menu=[NSMenu new];
 [menu addItemWithTitle:settingsURL?[@"PoE2HUD " stringByAppendingString:[NSBundle.mainBundle objectForInfoDictionaryKey:@"CFBundleShortVersionString"]]:@"Запуск PoE2HUD…" action:nil keyEquivalent:@""];
 if(settingsURL){

  [menu addItemWithTitle:(captureStatus?:@"Поиск…") action:nil keyEquivalent:@""];
  [menu addItemWithTitle:@"Разрешения записи экрана…" action:@selector(permissions:) keyEquivalent:@""].target=self;
  [menu addItem:NSMenuItem.separatorItem];
  NSMenuItem *automatic=[menu addItemWithTitle:@"Автоопределение окна PoE 2" action:@selector(source:) keyEquivalent:@""];
  [menu addItemWithTitle:@"Заголовок окна игры…" action:@selector(editWindowTitle:) keyEquivalent:@""].target=self;
  automatic.target=self;automatic.state=(selectedDisplay||pickedWindow)?NSControlStateValueOff:NSControlStateValueOn;
  if(@available(macOS 15.2,*)){
   NSMenuItem *manual=[menu addItemWithTitle:@"Выбрать окно PoE 2 через macOS…" action:@selector(pickGame:) keyEquivalent:@""];
   manual.target=self;manual.state=pickedWindow?NSControlStateValueOn:NSControlStateValueOff;
  }
  NSMenu *screens=[NSMenu new];
  NSInteger index=0;
  for(NSScreen *screen in NSScreen.screens){
   NSNumber *number=screen.deviceDescription[@"NSScreenNumber"];
   NSString *title=[NSString stringWithFormat:@"%ld · %@ (%.0f × %.0f)",(long)++index,screen.localizedName,screen.frame.size.width,screen.frame.size.height];
   NSMenuItem *choice=[screens addItemWithTitle:title action:@selector(source:) keyEquivalent:@""];
   choice.target=self;choice.representedObject=number;
   if(number.unsignedIntValue==selectedDisplay)choice.state=NSControlStateValueOn;
  }
  NSMenuItem *pick=[menu addItemWithTitle:@"Выбрать экран" action:nil keyEquivalent:@""];
  pick.submenu=screens;
  pick.state=selectedDisplay?NSControlStateValueOn:NSControlStateValueOff;
  [menu addItem:NSMenuItem.separatorItem];
  NSArray *labels=@[@"Настройки…",muted?@"Включить оверлей":@"Выключить оверлей",@"Пересчитать стаки",@"Обновить цены с poe.ninja"];
  SEL actions[]={@selector(settings:),@selector(toggleHUD:),@selector(scan:),@selector(rates:)};
  for(int i=0;i<4;i++)[menu addItemWithTitle:labels[i] action:actions[i] keyEquivalent:@""].target=self;
 }
 [menu addItem:NSMenuItem.separatorItem];
 if(updateStatus)[menu addItemWithTitle:updateStatus action:nil keyEquivalent:@""];
 if(!checking)[menu addItemWithTitle:@"Проверить обновления…" action:@selector(checkNow:) keyEquivalent:@""].target=self;
 NSMenuItem *automaticUpdates=[menu addItemWithTitle:@"Обновлять программу автоматически" action:@selector(automaticUpdates:) keyEquivalent:@""];
 automaticUpdates.target=self;automaticUpdates.state=autoUpdates()?NSControlStateValueOn:NSControlStateValueOff;
 [menu addItem:NSMenuItem.separatorItem];
 [menu addItemWithTitle:@"Выйти из PoE2HUD" action:@selector(terminate:) keyEquivalent:@""].target=NSApp;
 [menu popUpMenuPositioningItem:nil atLocation:NSMakePoint(0,-3) inView:button];
}
@end
static BOOL launchHUD(void){
 testing=[NSProcessInfo.processInfo.arguments containsObject:@"--selftest"];
 selectedDisplay=(CGDirectDisplayID)[NSUserDefaults.standardUserDefaults integerForKey:@"displayID"];
 controller=[HUDMenu new];
 [SCContentSharingPicker.sharedPicker addObserver:controller];
 statusItem=[NSStatusBar.systemStatusBar statusItemWithLength:NSSquareStatusItemLength];
 NSStatusBarButton *b=statusItem.button;
 b.image=[NSImage imageWithSystemSymbolName:@"diamond.inset.filled" accessibilityDescription:@"PoE2HUD"];
 if(!b.image)b.title=@"◆";
 b.toolTip=@"PoE2HUD"; b.target=controller;b.action=@selector(show:);
 [b sendActionOn:NSEventMaskRightMouseUp|NSEventMaskLeftMouseUp];
 backend=[NSTask new];
 for(NSString *p in @[@"/Library/Frameworks/Python.framework/Versions/Current/bin/python3",@"/opt/homebrew/bin/python3",@"/usr/local/bin/python3",@"/usr/bin/python3"]){
  if([NSFileManager.defaultManager isExecutableFileAtPath:p]){backend.executableURL=[NSURL fileURLWithPath:p];break;}
 }
 backend.arguments=@[@"-I",@"-u",[NSBundle.mainBundle pathForResource:@"PoE2" ofType:@"py"],testing?@"--selftest":@"--app"];
 NSPipe *input=[NSPipe pipe],*output=[NSPipe pipe];
 backend.standardInput=input;backend.standardOutput=output;
 NSError *err=nil;
 if(!backend.executableURL||![backend launchAndReturnError:&err]){
  NSAlert *a=[NSAlert new];a.messageText=@"Для PoE2HUD нужен Python 3.9 или новее";[a runModal];return NO;
 }
 dup2(output.fileHandleForReading.fileDescriptor,STDIN_FILENO);
 dup2(input.fileHandleForWriting.fileDescriptor,STDOUT_FILENO);
 [NSNotificationCenter.defaultCenter addObserverForName:NSApplicationWillTerminateNotification object:nil queue:nil usingBlock:^(NSNotification *n){if(backend.running)[backend terminate];}];
 WKWebViewConfiguration *config=[WKWebViewConfiguration new];
 config.preferences.inactiveSchedulingPolicy=WKInactiveSchedulingPolicyNone;
 config.websiteDataStore=WKWebsiteDataStore.nonPersistentDataStore;
 engine=[[WKWebView alloc]initWithFrame:NSMakeRect(0,0,1100,800) configuration:config];
 engine.navigationDelegate=controller;
 if(!testing){
  checkUpdates(NO);
  [NSTimer scheduledTimerWithTimeInterval:43200 repeats:YES block:^(NSTimer *timer){checkUpdates(NO);}];
 }
 if(testing)dispatch_after(dispatch_time(DISPATCH_TIME_NOW,8*NSEC_PER_SEC),dispatch_get_main_queue(),^{
 [engine evaluateJavaScript:@"JSON.stringify([location.pathname,typeof scan,document.getElementById('letter').length,window.ticks,l.value,notice.textContent,windowState.textContent,typeof data,Object.keys(data).length,matched])" completionHandler:^(id r,NSError *e){NSLog(@"HUD test %@ %@",r,e);[NSApp terminate:nil];}];
 });
 return YES;
}
