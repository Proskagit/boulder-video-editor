# D086 amendment 1: SigLIP 2 base's vision tower -> ONNX (pixel_values n x 3 x 224 x 224 in [-1, 1] -> the normalized 768 embedding),
# then float16 (the same embeddings as float32 on «Сочи»; int8 was wrong).
#   python export_siglip2_vision.py <checkpoint folder of google/siglip2-base-patch16-224> <out folder>
# Needs torch, transformers, onnx, onnxruntime. The result: <out>/siglip2_base_vision_fp16.onnx (pinned in src/Vision/Scenes).
import os, sys
import torch, onnx
from transformers import AutoModel
from onnxruntime.transformers import float16

model = AutoModel.from_pretrained(sys.argv[1]).eval()
out = sys.argv[2]
os.makedirs(out, exist_ok=True)


class Vision(torch.nn.Module):
    def __init__(self, m):
        super().__init__()
        self.m = m

    def forward(self, pixel_values):
        e = self.m.get_image_features(pixel_values=pixel_values)
        e = getattr(e, 'pooler_output', e)
        return torch.nn.functional.normalize(e, dim=-1)


fp32 = os.path.join(out, 'siglip2-vision.onnx')
torch.onnx.export(Vision(model).eval(), (torch.randn(1, 3, 224, 224),), fp32, input_names=['pixel_values'], output_names=['embedding'],
                  dynamic_axes={'pixel_values': {0: 'n'}, 'embedding': {0: 'n'}}, opset_version=17, dynamo=False)
fp16 = os.path.join(out, 'siglip2_base_vision_fp16.onnx')
onnx.save(float16.convert_float_to_float16(onnx.load(fp32), keep_io_types=True), fp16)
print(fp16, os.path.getsize(fp16), 'bytes')
