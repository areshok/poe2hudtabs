#import <Cocoa/Cocoa.h>
#import <Carbon/Carbon.h>
#import <ScreenCaptureKit/ScreenCaptureKit.h>
static NSRect gameBounds;
static CGDirectDisplayID selectedDisplay;
static NSString *captureStatus;
#include "WindowStream.h"
static BOOL captureDenied;
static SCContentFilter *pickedWindow;
static CGWindowID pickedID;
static pid_t gameOwner;
static NSString *windowTitle(void){
 NSString *title=[NSUserDefaults.standardUserDefaults stringForKey:@"PoE2WindowTitle"];
 return title.length?title:@"Path of Exile 2";
}
static BOOL allowed(void);
static NSInteger captureGeneration;
static NSPanel *details;
static BOOL expanded;
static void syncHUD(void);
static NSColor *rgb(int c){return [NSColor colorWithRed:(c>>16)/255. green:((c>>8)&255)/255. blue:(c&255)/255. alpha:1];}
static void skin(NSView *v,int fill,int edge,CGFloat radius){
 v.wantsLayer=YES;v.layer.backgroundColor=rgb(fill).CGColor;v.layer.cornerRadius=radius;
 v.layer.borderColor=rgb(edge).CGColor;v.layer.borderWidth=1;
}
static NSTextField *caption(NSView *view,NSString *str,CGFloat x,CGFloat y,CGFloat w,CGFloat size,int color){
 NSTextField *f=[NSTextField labelWithString:str?:@""];
 f.font=[NSFont systemFontOfSize:size weight:NSFontWeightSemibold];
 f.textColor=rgb(color);f.lineBreakMode=NSLineBreakByTruncatingTail;
 f.frame=NSMakeRect(x,y,w,ceil(size*1.45));[view addSubview:f];return f;
}
@interface PriceButton : NSButton
@end
@implementation PriceButton
- (BOOL)acceptsFirstMouse:(NSEvent *)event { return YES; }
- (void)requestRates:(id)sender {
 if(self.tag==3){expanded=!expanded;syncHUD();return;}
 self.enabled=NO;
 puts(self.tag==2?"refresh":self.tag?"unit":"rates");fflush(stdout);
 dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 2*NSEC_PER_SEC),dispatch_get_main_queue(),^{self.enabled=YES;});
}
@end
static NSPanel *glass,*bar;
static BOOL hud,muted,collectionOnly;
static NSPanel *makeWindow(NSRect rect){
 NSPanel *w=[[NSPanel alloc]initWithContentRect:rect styleMask:NSWindowStyleMaskBorderless|NSWindowStyleMaskNonactivatingPanel backing:NSBackingStoreBuffered defer:NO];
 w.level=NSScreenSaverWindowLevel;
 w.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorFullScreenAuxiliary|NSWindowCollectionBehaviorStationary|NSWindowCollectionBehaviorIgnoresCycle;
 w.hidesOnDeactivate=NO;w.opaque=NO;w.backgroundColor=NSColor.clearColor;w.hasShadow=NO;
 return w;
}
static void hideHUD(void){[details orderOut:nil];[glass orderOut:nil];[bar orderOut:nil];}
static void drawHUD(NSDictionary *d){
 collectionOnly=[d[@"info"][@"collection"] boolValue];
 NSRect screen=NSIsEmptyRect(gameBounds)?NSScreen.screens.firstObject.frame:gameBounds;
 if(!glass){glass=makeWindow(screen);glass.ignoresMouseEvents=YES;bar=makeWindow(NSMakeRect(0,0,560,50));details=makeWindow(NSMakeRect(0,0,354,350));details.movableByWindowBackground=YES;details.hasShadow=YES;}
 [glass setFrame:screen display:NO];
 for(NSView *v in glass.contentView.subviews.copy)[v removeFromSuperview];
 for(NSView *v in bar.contentView.subviews.copy)[v removeFromSuperview];
 CGFloat bottom=screen.size.height,left=screen.size.width;
 for(NSArray *row in d[@"cells"]){
 CGFloat x=[row[0] doubleValue]*screen.size.width,w=[row[2] doubleValue]*screen.size.width;
 CGFloat y=(1-[row[1] doubleValue]-[row[3] doubleValue])*screen.size.height;
 left=MIN(left,x);bottom=MIN(bottom,y);
 NSString *str=row[4];if(!str.length)continue;
 if(!collectionOnly&&[d[@"info"][@"tablet"] boolValue]&&[str containsString:@"–"]){
  NSArray *ends=[str componentsSeparatedByString:@"–"];
  CGFloat line=MAX(8,MIN(14,round(w*.23)));
  for(int k=0;k<2;k++){
   NSString *value=k?[[ends[1] componentsSeparatedByString:@" "] firstObject]:[ends[0] stringByAppendingString:@"–"];
   NSTextField *label=caption(glass.contentView,value,round(x),round(y)+(1-k)*line,round(w),line*.74,0xffdb94);
   label.frame=NSMakeRect(round(x),round(y)+(1-k)*line,round(w),line);
   label.drawsBackground=YES;label.backgroundColor=rgb(0x10141b);label.alignment=NSTextAlignmentCenter;
  }
  continue;
 }
 NSTextField *f=[NSTextField labelWithString:str];
 CGFloat h=MAX(10,MIN(22,round(w*.29)));
 f.alignment=NSTextAlignmentCenter;f.drawsBackground=NO;skin(f,0x10141b,0x38332b,3);
 f.backgroundColor=[NSColor colorWithRed:.03 green:.025 blue:.02 alpha:.92];
 f.textColor=[str hasPrefix:@"?"]?rgb(0xff9967):[str hasPrefix:@"*"]?rgb(0x71dfce):[NSColor colorWithRed:1 green:.92 blue:.73 alpha:1];
 CGFloat size=h*.76;
 do{f.font=[NSFont boldSystemFontOfSize:size];size-=.5;}while(f.intrinsicContentSize.width>w&&size>6);
 f.frame=NSMakeRect(round(x),round(y),round(w),h);
 [glass.contentView addSubview:f];
 }
 NSArray *anchor=d[@"anchor"];
 CGFloat bx=left,by=bottom-screen.size.height*.10-25;
 if(anchor.count==2){
 bx=[anchor[0] doubleValue]*screen.size.width-280;
 by=(1-[anchor[1] doubleValue])*screen.size.height-25;
 }
 CGFloat bw=collectionOnly?104:560,bh=collectionOnly?30:50;
 if(collectionOnly){bx+=280-bw/2;by+=25-bh/2;}
 [bar setFrame:NSMakeRect(screen.origin.x+round(MAX(2,MIN(bx,screen.size.width-bw-2))),screen.origin.y+round(MAX(2,MIN(by,screen.size.height-bh-2))),bw,bh) display:NO];
 NSView *v=bar.contentView;skin(v,0x10141c,0x886b43,9);
 NSDictionary *info=d[@"info"];
 NSInteger missing=[info[@"missing"] integerValue];
 NSString *meta=[NSString stringWithFormat:@"%@  ·  %@ ст.  ·  без цены %ld",info[@"title"]?:@"Тайник",info[@"count"]?:@0,(long)missing];
 if([info[@"tablet"] boolValue]&&![info[@"mixed"] boolValue])meta=[NSString stringWithFormat:@"%@ · %@ шт. · ? %ld",info[@"title"],info[@"count"],(long)missing];
 if(!collectionOnly)caption(v,meta,14,28,232,11,missing?0xffba83:0x9caec2);
 if(!collectionOnly)caption(v,info[@"value"]?:d[@"summary"],13,3,226,17,0xffdb94);
 NSArray *titles=@[d[@"unit"]?:@"⇄",@"Стаки",@"Сводка"];
 NSArray *tips=@[@"Сменить валюту оценки",@"Пересчитать без сети",@"Открыть или закрыть сводку"];
 for(int i=0;i<(collectionOnly?1:4);i++){
 BOOL close=i==3;
 PriceButton *b=[[PriceButton alloc]initWithFrame:collectionOnly?NSMakeRect(2,2,100,26):close?NSMakeRect(310,306,30,30):NSMakeRect(239+i*106,9,100,32)];
 b.bordered=NO;b.title=close?@"×":titles[i];
 b.attributedTitle=[[NSAttributedString alloc]initWithString:b.title attributes:@{NSForegroundColorAttributeName:rgb(i==2?0x15181c:0xe6edf7),NSFontAttributeName:[NSFont boldSystemFontOfSize:13]}];
 skin(b,i==2?0xe4bf7c:0x222c39,i==2?0xffdb94:0x344354,6);
 b.tag=i==0?1:i==1?2:3;b.toolTip=close?@"Закрыть":tips[i];b.target=b;b.action=@selector(requestRates:);
 if(!close)[v addSubview:b];
 else{
 NSView *card=details.contentView;
 for(NSView *old in card.subviews.copy)[old removeFromSuperview];
 skin(card,0x10141c,0x886b43,10);[card addSubview:b];
 static BOOL placed;
 if(!placed){
 [details setFrameOrigin:NSMakePoint(screen.origin.x+MAX(0,MIN(screen.size.width-364,bx+640)),screen.origin.y+MAX(0,MIN(screen.size.height-360,by+70)))];placed=YES;
 }
 caption(card,@"POE 2   /   ТАЙНИК",16,316,280,11,0xe4bf7c);
 caption(card,info[@"league"],16,291,318,15,0xf4f5fa);
 caption(card,meta,16,267,322,12,missing?0xffba83:0x71dfce);
 caption(card,([info[@"tablet"] boolValue]&&![info[@"mixed"] boolValue])?@"ПЛИТКИ НА СТРАНИЦЕ":@"САМЫЕ ДОРОГИЕ СТАКИ",16,233,320,11,0xa2b4c9);
 int j=0;
 for(NSArray *item in info[@"leaders"]){
 CGFloat y=203-27*j++;
 caption(card,item[1],16,y,168,12,0xe4e9ef).toolTip=item[1];
 caption(card,item[2],185,y,47,12,0xa2b4c9).alignment=NSTextAlignmentRight;
 caption(card,item[3],234,y,104,12,0xffdb94).alignment=NSTextAlignmentRight;
 }
 if(!j)caption(card,@"Нет оценённых стаков",16,201,310,13,0xa2b4c9);
 caption(card,([info[@"tablet"] boolValue]&&![info[@"mixed"] boolValue])?@"За плитку · диапазон по редкостям":@"* Введено вручную   ·   0 — меньше 0,01",16,36,320,11,0x71dfce);
 caption(card,d[@"status"],16,12,320,12,0xa2b4c9);
 }
 }

}

static NSPanel *panel;
static EventHotKeyRef key,refreshKey;
static NSPanel *probe;
static int generation;
static void testPanel(void){
 if(!probe){
 probe=makeWindow(NSMakeRect(0,0,390,52));
 probe.ignoresMouseEvents=YES;
 probe.backgroundColor=[NSColor colorWithRed:.055 green:.14 blue:.14 alpha:.97];
 NSTextField *f=[NSTextField labelWithString:@"PoE 2   •   Тест оверлея macOS"];
 f.textColor=NSColor.whiteColor;f.font=[NSFont boldSystemFontOfSize:18];
 f.frame=NSMakeRect(10,12,370,28);f.alignment=NSTextAlignmentCenter;
 [probe.contentView addSubview:f];
 }
 NSRect r=NSScreen.screens.firstObject.frame;
 [probe setFrameOrigin:NSMakePoint(NSMidX(r)-195,NSMaxY(r)-120)];
 [probe orderFrontRegardless];
 int current=++generation;
 dispatch_after(dispatch_time(DISPATCH_TIME_NOW,10*NSEC_PER_SEC),dispatch_get_main_queue(),^{if(current==generation)[probe orderOut:nil];});
}
static BOOL allowed(void);
static void report(void){
 printf("visibility %d %d %d %d %ld %d %d\n",glass.visible,bar.visible,panel.visible,probe.visible,(long)panel.level,muted,allowed());fflush(stdout);
}
static BOOL onlyGame=YES, wantsPanel;
static BOOL gameProcess(pid_t pid){
 if(pid<=0)return NO;
 NSTask *task=[NSTask new];NSPipe *pipe=[NSPipe pipe];
 task.executableURL=[NSURL fileURLWithPath:@"/bin/ps"];
 task.arguments=@[@"-p",[@(pid) stringValue],@"-o",@"comm="];
 task.standardOutput=pipe;task.standardError=NSFileHandle.fileHandleWithNullDevice;
 if(![task launchAndReturnError:nil])return NO;
 NSData *data=pipe.fileHandleForReading.readDataToEndOfFile;
 NSString *path=[[[[NSString alloc]initWithData:data encoding:NSUTF8StringEncoding] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet] stringByReplacingOccurrencesOfString:@"\\" withString:@"/"];
 NSString *exe=path.lastPathComponent.lowercaseString;
 return [@[@"pathofexilesteam.exe",@"pathofexile.exe",@"pathofexile_x64steam.exe",@"pathofexile_x64.exe",@"pathofexileclient"] containsObject:exe];
}
static void captureReply(NSNumber *ticket,NSString *state,NSData *png){
 NSString *encoded=png?[png base64EncodedStringWithOptions:0]:@"";
 printf("capture %lld %s %s\n",ticket.longLongValue,state.UTF8String,encoded.UTF8String);
 fflush(stdout);
}
static void captureGame(NSNumber *ticket,BOOL ask){
 NSInteger epoch=++captureGeneration;
 if(@available(macOS 14.0,*)){
  if(!pickedWindow&&(captureDenied||!CGPreflightScreenCaptureAccess())){
   captureReply(ticket,@"permission",nil);return;
  }
  // Prefer an exact title, with process detection for wrappers that omit it.
  NSArray *windows=CFBridgingRelease(CGWindowListCopyWindowInfo(kCGWindowListOptionOnScreenOnly|kCGWindowListExcludeDesktopElements,kCGNullWindowID));
  CGWindowID target=0;
  pid_t owner=0;
  CGFloat area=0;
  BOOL exact=NO;
  NSString *wanted=windowTitle();
  CGDirectDisplayID displayID=selectedDisplay;
  if(displayID&&!allowed()){captureReply(ticket,@"foreground",nil);return;}
  __block CGRect gameRect=CGRectZero;
  if(!displayID)for(NSDictionary *info in windows){
   CGRect rect;
   if(!CGRectMakeWithDictionaryRepresentation((__bridge CFDictionaryRef)info[@"kCGWindowBounds"],&rect))continue;
   if(rect.size.width<640||rect.size.height<400)continue;
   pid_t pid=[info[@"kCGWindowOwnerPID"] intValue];
   NSString *name=[info[@"kCGWindowOwnerName"] lowercaseString];
   if(pid==getpid()||pid<=0)continue;
   if(pickedWindow&&[info[@"kCGWindowNumber"] unsignedIntValue]!=pickedID)continue;
   NSString *title=[info[@"kCGWindowName"] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
   BOOL match=title.length&&[title caseInsensitiveCompare:wanted]==NSOrderedSame;
   if((exact&&!match)||(match==exact&&rect.size.width*rect.size.height<=area))continue;
   if(!pickedWindow&&!match&&(!([name containsString:@"wine"]||[name containsString:@"exile"]||[name containsString:@"sikarugir"])||!gameProcess(pid)))continue;
   exact=match;
   gameRect=rect;
   target=[info[@"kCGWindowNumber"] unsignedIntValue];owner=pid;area=rect.size.width*rect.size.height;
  }
  if(!displayID)gameOwner=owner;
  if(!target&&!displayID){captureReply(ticket,@"waiting",nil);return;}
  SCContentFilter *chosen=pickedWindow;
  if(chosen){
   if(video.failed){captureReply(ticket,@"ended",nil);return;}
   if(!video.png.length||NSProcessInfo.processInfo.systemUptime-video.last>4){
    captureReply(ticket,@"pending",nil);return;
   }
   NSRect next=NSMakeRect(gameRect.origin.x,NSMaxY(NSScreen.screens.firstObject.frame)-CGRectGetMaxY(gameRect),gameRect.size.width,gameRect.size.height);
   BOOL moved=!NSEqualRects(gameBounds,next);gameBounds=next;
   captureReply(ticket,moved?@"moved":@"ok",video.png);return;
  }
  void (^resolve)(SCShareableContent *,NSError *)=^(SCShareableContent *content,NSError *error){
   if(error.code==SCStreamErrorUserDeclined)dispatch_async(dispatch_get_main_queue(),^{if(epoch==captureGeneration)captureDenied=YES;});
   if(error){captureReply(ticket,error.code==SCStreamErrorUserDeclined?@"permission":@"unavailable",nil);return;}
   SCContentFilter *filter=nil;
   CGRect bounds=CGRectZero;
   if(displayID){
    SCDisplay *display=nil;
    for(SCDisplay *candidate in content.displays)if(candidate.displayID==displayID)display=candidate;
    if(!display){captureReply(ticket,@"disconnected",nil);return;}
    NSMutableArray *excluded=[NSMutableArray array];
    for(SCRunningApplication *app in content.applications)
     if(app.processID==getpid())[excluded addObject:app];
    filter=[[SCContentFilter alloc]initWithDisplay:display excludingApplications:excluded exceptingWindows:@[]];
    bounds=display.frame;
   }else{
    SCWindow *window=nil;
    for(SCWindow *candidate in content.windows){
     if(candidate.windowID==target&&candidate.owningApplication.processID==owner){window=candidate;break;}
    }
    if(!window){captureReply(ticket,error?@"unavailable":@"waiting",nil);return;}
    filter=[[SCContentFilter alloc]initWithDesktopIndependentWindow:window];
    bounds=window.frame;
   }
   SCStreamConfiguration *cfg=[SCStreamConfiguration new];
   double scale=MIN(filter.pointPixelScale,MIN(1080.0/bounds.size.height,3840.0/bounds.size.width));
   if(scale<=0){captureReply(ticket,@"unavailable",nil);return;}
   cfg.width=lround(bounds.size.width*scale);cfg.height=lround(bounds.size.height*scale);
   cfg.showsCursor=NO;cfg.ignoreShadowsSingleWindow=YES;
   [SCScreenshotManager captureImageWithFilter:filter configuration:cfg completionHandler:^(CGImageRef image,NSError *err){
    @autoreleasepool{
     if(err.code==SCStreamErrorUserDeclined)dispatch_async(dispatch_get_main_queue(),^{if(epoch==captureGeneration)captureDenied=YES;});
     if(!image||err){captureReply(ticket,err.code==SCStreamErrorUserDeclined?@"permission":@"unavailable",nil);return;}
     NSBitmapImageRep *bitmap=[[NSBitmapImageRep alloc]initWithCGImage:image];
     NSData *png=[bitmap representationUsingType:NSBitmapImageFileTypePNG properties:@{}];
     if(!png.length){captureReply(ticket,@"unavailable",nil);return;}
     dispatch_async(dispatch_get_main_queue(),^{
      if(epoch!=captureGeneration){captureReply(ticket,@"waiting",nil);return;}
      NSRect next=NSMakeRect(bounds.origin.x,NSMaxY(NSScreen.screens.firstObject.frame)-CGRectGetMaxY(bounds),bounds.size.width,bounds.size.height);
      BOOL moved=!NSEqualRects(gameBounds,next);
      gameBounds=next;
      captureReply(ticket,moved?@"moved":@"ok",png);
     });
    }
   }];
  };
  [SCShareableContent getShareableContentExcludingDesktopWindows:YES onScreenWindowsOnly:YES completionHandler:resolve];
 }else captureReply(ticket,@"unsupported",nil);
}

static BOOL allowed(void){
 if(!onlyGame)return YES;
 NSRunningApplication *a=NSWorkspace.sharedWorkspace.frontmostApplication;
 static pid_t last=-1;static BOOL game;
 if(!a)return NO;
 if(gameOwner>0&&a.processIdentifier==gameOwner)return YES;
 if(last!=a.processIdentifier){
 last=a.processIdentifier;
 game=([a.localizedName.lowercaseString containsString:@"wine"]||[a.executableURL.lastPathComponent.lowercaseString containsString:@"wine"]||[a.localizedName.lowercaseString containsString:@"exile"]||[a.bundleIdentifier isEqual:@"com.GGG.PathOfExile2"])&&gameProcess(last);
 }
 return game;
}
static void syncHUD(void){
 if(muted||!allowed()){hideHUD();[panel orderOut:nil];return;}
 if(hud){[panel orderOut:nil];[glass orderFrontRegardless];[bar orderFrontRegardless];if(expanded&&!collectionOnly)[details orderFrontRegardless];else [details orderOut:nil];}
 else {hideHUD();if(wantsPanel)[panel orderFrontRegardless];else [panel orderOut:nil];}
}

static void toggle(void){
 muted=!muted;
 syncHUD();
}
static OSStatus pressed(EventHandlerCallRef handler,EventRef e,void *ctx){
 EventHotKeyID idv;
 GetEventParameter(e,kEventParamDirectObject,typeEventHotKeyID,NULL,sizeof(idv),NULL,&idv);
 if(idv.id==2){puts("refresh");fflush(stdout);syncHUD();}else toggle();report();return noErr;}
#include "Menu.h"
int main(){@autoreleasepool{
 [NSApplication sharedApplication];
 [NSApp setActivationPolicy:NSApplicationActivationPolicyAccessory];
 if(!launchHUD())return 1;
 panel=[[NSPanel alloc]initWithContentRect:NSMakeRect(0,0,410,128) styleMask:NSWindowStyleMaskBorderless|NSWindowStyleMaskNonactivatingPanel backing:NSBackingStoreBuffered defer:NO];
 panel.level=NSScreenSaverWindowLevel;
 panel.collectionBehavior=NSWindowCollectionBehaviorCanJoinAllSpaces|NSWindowCollectionBehaviorFullScreenAuxiliary|NSWindowCollectionBehaviorStationary|NSWindowCollectionBehaviorIgnoresCycle;
 panel.hidesOnDeactivate=NO;
 panel.movableByWindowBackground=YES;
 panel.backgroundColor=[NSColor colorWithRed:.09 green:.12 blue:.14 alpha:.96];
 NSRect r=NSScreen.mainScreen.visibleFrame;
 [panel setFrameTopLeftPoint:NSMakePoint(NSMaxX(r)-430,NSMaxY(r)-30)];
 PriceButton *button=[[PriceButton alloc]initWithFrame:NSMakeRect(10,6,162,32)];
 button.bezelStyle=NSBezelStyleRounded;
 button.title=@"Цены с poe.ninja ↻";
 button.target=button;button.action=@selector(requestRates:);
 [panel.contentView addSubview:button];
 NSTextField *status=[NSTextField labelWithString:@"Загрузка…"];
 status.frame=NSMakeRect(178,11,220,21);status.textColor=NSColor.whiteColor;
 [panel.contentView addSubview:status];
 NSMutableArray *labels=[NSMutableArray array];
 for(int i=0;i<25;i++){
 NSTextField *f=[NSTextField labelWithString:@""];
 f.frame=NSMakeRect(15,86-i*36,380,32);
 f.font=[NSFont systemFontOfSize:i==1?21:14 weight:NSFontWeightMedium];
 f.textColor=i==1?[NSColor colorWithRed:1 green:.84 blue:.57 alpha:1]:NSColor.whiteColor;
 f.lineBreakMode=NSLineBreakByTruncatingTail;
 [panel.contentView addSubview:f];[labels addObject:f];
 }
 if(RegisterEventHotKey(15,controlKey|optionKey,(EventHotKeyID){'POE2',2},GetApplicationEventTarget(),0,&refreshKey)){puts("busy");fflush(stdout);}
 [NSWorkspace.sharedWorkspace.notificationCenter addObserverForName:NSWorkspaceActiveSpaceDidChangeNotification object:nil queue:NSOperationQueue.mainQueue usingBlock:^(NSNotification *note){
 syncHUD();
 if(probe.visible)[probe orderFrontRegardless];
 }];
 [NSWorkspace.sharedWorkspace.notificationCenter addObserverForName:NSWorkspaceDidActivateApplicationNotification object:nil queue:NSOperationQueue.mainQueue usingBlock:^(NSNotification *note){
 syncHUD();report();
 }];
 [NSTimer scheduledTimerWithTimeInterval:.35 repeats:YES block:^(NSTimer *timer){
 if(hud&&NSProcessInfo.processInfo.systemUptime-confirmed>3.5){hud=NO;syncHUD();report();puts("refresh");fflush(stdout);}
 BOOL visible=glass.visible||bar.visible||panel.visible;
 if(visible!=(!muted&&(hud||wantsPanel)&&allowed())){syncHUD();report();}
 }];
 EventTypeSpec spec={kEventClassKeyboard,kEventHotKeyPressed};
 InstallApplicationEventHandler(pressed,1,&spec,NULL,NULL);
 dispatch_async(dispatch_get_global_queue(0,0),^{
 char buf[65536];
 while(fgets(buf,sizeof buf,stdin)){@autoreleasepool{
 NSDictionary *d=[NSJSONSerialization JSONObjectWithData:[NSData dataWithBytes:buf length:strlen(buf)] options:0 error:nil];
 dispatch_sync(dispatch_get_main_queue(),^{
 if(d[@"captureStatus"])captureStatus=d[@"captureStatus"];
 if(d[@"server"]){
 settingsURL=[NSURL URLWithString:d[@"server"]];
 [engine loadRequest:[NSURLRequest requestWithURL:[settingsURL URLByAppendingPathComponent:@"engine"]]];
 }
 if(d[@"confirmed"])confirmed=NSProcessInfo.processInfo.systemUptime;
 if(d[@"capture"])captureGame(d[@"capture"],[d[@"ask"] boolValue]);
 if(d[@"manualCapture"]){captureGeneration++;gameBounds=NSZeroRect;}
 if(d[@"key"]){
 EventHotKeyRef next=NULL;
 OSStatus err=RegisterEventHotKey([d[@"key"] unsignedIntValue],[d[@"mods"] unsignedIntValue],(EventHotKeyID){'POE2',1},GetApplicationEventTarget(),0,&next);
 if(!err){if(key)UnregisterEventHotKey(key);key=next;}
 puts(err?"error":"ok");fflush(stdout);
 }
 if(d[@"status"])status.stringValue=d[@"status"];
 if(d[@"lines"]){
 NSArray *lines=d[@"lines"];
 NSInteger n=MIN(MIN(lines.count,25),MAX(3,(NSInteger)(panel.screen.visibleFrame.size.height-72)/27));
 NSRect frame=panel.frame;
 CGFloat top=NSMaxY(frame);
 frame.size.height=27*n+60;
 frame.origin.y=MAX(NSMinY(panel.screen.visibleFrame),top-frame.size.height);
 [panel setFrame:frame display:YES];
 for(int i=0;i<25;i++){
 NSTextField *f=labels[i];f.hidden=i>=n;
 if(i<n){f.frame=NSMakeRect(14,frame.size.height-39-i*27,382,27);
 f.stringValue=(i==n-1&&lines.count>n)?[NSString stringWithFormat:@"Ещё %ld в браузере",(long)lines.count-n+1]:lines[i];}
 }
 }
 if(d[@"cells"]){
 hud=([d[@"cells"] count]>0||[d[@"info"][@"tablet"] boolValue])&&NSProcessInfo.processInfo.systemUptime-confirmed<3.5;
 if(hud){wantsPanel=NO;drawHUD(d);}
 else hideHUD();
 }
 if(d[@"show"]&&!hud)wantsPanel=YES;
 if(d[@"hide"]){wantsPanel=NO;hud=NO;}
 if(d[@"onlyGame"])onlyGame=[d[@"onlyGame"] boolValue];
 if(d[@"show"]||d[@"hide"]||d[@"cells"]||d[@"onlyGame"])syncHUD();
 if(d[@"test"])testPanel();
 if(d[@"toggle"])toggle();
 if(d[@"onlyGame"]||d[@"test"]||d[@"toggle"]||d[@"cells"]||d[@"show"]||d[@"hide"])report();
 });
 }}
 exit(0);
 });
 [NSApp run];
}return 0;}
