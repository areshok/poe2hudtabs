#import <CoreImage/CoreImage.h>
#import <CoreMedia/CoreMedia.h>

// One session for the window explicitly shared through the system picker.
@interface HUDVideo : NSObject<SCStreamDelegate,SCStreamOutput>
@property(nonatomic,strong) SCStream *stream;
@property(nonatomic,strong) CIContext *context;
@property(nonatomic,strong) NSData *png;
@property(nonatomic) double last;
@property(nonatomic) BOOL failed;
@end
static HUDVideo *video;
@implementation HUDVideo
-(void)stop {
 SCStream *s=self.stream;
 self.stream=nil;
 [s stopCaptureWithCompletionHandler:nil];
 self.png=nil;
}
-(void)stream:(SCStream *)s didStopWithError:(NSError *)error {
 dispatch_async(dispatch_get_main_queue(),^{if(self.stream==s){self.failed=YES;self.png=nil;}});
}
-(void)stream:(SCStream *)s didOutputSampleBuffer:(CMSampleBufferRef)sample ofType:(SCStreamOutputType)type {
 @autoreleasepool {
 if(type!=SCStreamOutputTypeScreen||!CMSampleBufferIsValid(sample))return;
 NSArray *attachments=(__bridge NSArray *)CMSampleBufferGetSampleAttachmentsArray(sample,false);
 NSNumber *status=attachments.firstObject[SCStreamFrameInfoStatus];
 if(!status)return;
 if(status.integerValue==SCFrameStatusIdle){
  dispatch_async(dispatch_get_main_queue(),^{if(self.stream==s&&self.png)self.last=NSProcessInfo.processInfo.systemUptime;});
  return;
 }
 if(status.integerValue!=SCFrameStatusComplete){
  dispatch_async(dispatch_get_main_queue(),^{if(self.stream==s)self.png=nil;});
  return;
 }
 CVPixelBufferRef buffer=CMSampleBufferGetImageBuffer(sample);
 if(!buffer)return;
 CIImage *frame=[CIImage imageWithCVPixelBuffer:buffer];
 CGColorSpaceRef space=CGColorSpaceCreateWithName(kCGColorSpaceSRGB);
 NSData *png=[self.context PNGRepresentationOfImage:frame format:kCIFormatRGBA8 colorSpace:space options:@{}];
 CGColorSpaceRelease(space);
 dispatch_async(dispatch_get_main_queue(),^{
  if(self.stream==s&&!self.failed){self.png=png;self.last=NSProcessInfo.processInfo.systemUptime;}
 });
 }
}
-(void)start:(SCContentFilter *)filter bounds:(CGRect)bounds {
 SCStreamConfiguration *cfg=[SCStreamConfiguration new];
 double scale=MIN(filter.pointPixelScale,MIN(1080.0/bounds.size.height,3840.0/bounds.size.width));
 cfg.width=lround(bounds.size.width*scale);cfg.height=lround(bounds.size.height*scale);
 cfg.minimumFrameInterval=CMTimeMake(1,2);
 cfg.pixelFormat=kCVPixelFormatType_32BGRA;
 cfg.showsCursor=NO;cfg.ignoreShadowsSingleWindow=YES;cfg.capturesAudio=NO;
 self.context=[CIContext contextWithOptions:nil];
 SCStream *s=[[SCStream alloc]initWithFilter:filter configuration:cfg delegate:self];
 self.stream=s;
 NSError *err=nil;
 if(![s addStreamOutput:self type:SCStreamOutputTypeScreen sampleHandlerQueue:dispatch_queue_create("hud.frame",DISPATCH_QUEUE_SERIAL) error:&err]){self.failed=YES;return;}
 [s startCaptureWithCompletionHandler:^(NSError *e){if(e)[self stream:s didStopWithError:e];}];
}
@end
