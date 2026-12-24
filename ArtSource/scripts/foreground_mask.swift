import Foundation
import Vision
import CoreImage
let a = CommandLine.arguments
let img = CIImage(contentsOf: URL(fileURLWithPath: a[1]))!
let h = VNImageRequestHandler(ciImage: img)
let r = VNGenerateForegroundInstanceMaskRequest()
try h.perform([r])
guard let o = r.results?.first else { print("none"); exit(1) }
print("instances", o.allInstances.count)
let m = try o.generateScaledMaskForImage(forInstances: o.allInstances, from: h)
let ci = CIImage(cvPixelBuffer: m)
try CIContext().writePNGRepresentation(of: ci, to: URL(fileURLWithPath: a[2]), format: .L8, colorSpace: CGColorSpace(name: CGColorSpace.linearGray)!)
