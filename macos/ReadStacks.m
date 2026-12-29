#import <Vision/Vision.h>
#import <Foundation/Foundation.h>
int main(){@autoreleasepool{
 NSData *img=[[NSFileHandle fileHandleWithStandardInput] readDataToEndOfFile];
 VNRecognizeTextRequest *req=[VNRecognizeTextRequest new];
 req.usesLanguageCorrection=NO;
 req.recognitionLevel=VNRequestTextRecognitionLevelAccurate;
 req.minimumTextHeight=0.005;
 VNImageRequestHandler *h=[[VNImageRequestHandler alloc]initWithData:img options:@{}];
 if(![h performRequests:@[req] error:nil])return 1;
 NSMutableArray *out=[NSMutableArray array];
 for(VNRecognizedTextObservation *o in req.results){
 NSString *s=[o topCandidates:1].firstObject.string;
 CGRect b=o.boundingBox;
 if(s)[out addObject:@[s,@(CGRectGetMidY(b))]];
 }
 [[NSFileHandle fileHandleWithStandardOutput] writeData:[NSJSONSerialization dataWithJSONObject:out options:0 error:nil]];
}return 0;}
