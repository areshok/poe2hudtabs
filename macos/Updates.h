static BOOL checking;
static NSString *updateStatus;
static BOOL autoUpdates(void){
 return ![NSUserDefaults.standardUserDefaults boolForKey:@"disableAutoUpdates"];
}
static void checkUpdates(BOOL manual){
 if(testing||checking||(!manual&&!autoUpdates()))return;
 checking=YES;
 updateStatus=@"Проверяю GitHub…";
 NSURL *python=backend.executableURL;
 NSString *script=[NSBundle.mainBundle pathForResource:@"Update" ofType:@"py"];
 dispatch_async(dispatch_get_global_queue(QOS_CLASS_UTILITY,0),^{
  NSTask *task=[NSTask new];task.executableURL=python;
  task.arguments=@[@"-I",script];
  NSPipe *out=[NSPipe pipe];task.standardOutput=out;
  NSString *result=nil;
  if([task launchAndReturnError:nil]){
   NSData *data=out.fileHandleForReading.readDataToEndOfFile;
   [task waitUntilExit];
   if(task.terminationStatus==0)result=[[[NSString alloc]initWithData:data encoding:NSUTF8StringEncoding] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
  }
  dispatch_async(dispatch_get_main_queue(),^{
   checking=NO;
   updateStatus=result.length?result:@"Ошибка проверки обновлений";
   if([result isEqual:@"restart"]){
    NSTask *reopen=[NSTask new];
    reopen.executableURL=[NSURL fileURLWithPath:@"/bin/sh"];
    reopen.arguments=@[@"-c",@"sleep 2; exec /usr/bin/open -n \"$1\"",@"hud",NSBundle.mainBundle.bundlePath];
    reopen.standardOutput=NSFileHandle.fileHandleWithNullDevice;
    if([reopen launchAndReturnError:nil]){[NSApp terminate:nil];return;}
    updateStatus=@"Перезапустите PoE2HUD";
   }
   if(manual){NSAlert *alert=[NSAlert new];alert.messageText=@"Обновление PoE2HUD";alert.informativeText=updateStatus;[NSApp activateIgnoringOtherApps:YES];[alert runModal];}
  });
 });
}
