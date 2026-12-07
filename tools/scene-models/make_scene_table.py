# D086 amendment 1: the scene table of «scene-v1» — the prompts' SigLIP 2 base text embeddings (computed once here; the application has no
# tokenizer), the model's logit scale, each scene's energy 1–5, its Jamendo tags and its short names. Run with torch + transformers and the
# checkpoint google/siglip2-base-patch16-224 (Apache-2.0):  python make_scene_table.py <checkpoint folder> <out json>
import json, sys
import torch
from transformers import AutoModel, AutoProcessor

# prompt, energy, Jamendo tags, ru, en
SCENES = [
    ('a calm landscape of mountains, hills or forest', 1, ['ambient', 'peaceful', 'acoustic'], 'природа', 'nature'),
    ('the sea, a beach and waves', 2, ['chill', 'lounge', 'summer'], 'море', 'the sea'),
    ('a sunset or sunrise over the sea', 1, ['romantic', 'ambient', 'calm'], 'закат', 'a sunset'),
    ('a waterfall, a river or a lake', 2, ['ambient', 'peaceful', 'nature'], 'вода', 'water'),
    ('flowers, plants and leaves up close', 1, ['acoustic', 'peaceful', 'soft'], 'растения', 'plants'),
    ('a sleeping or resting animal', 1, ['calm', 'soft', 'relaxing'], 'спящее животное', 'a resting animal'),
    ('a cat or a dog', 2, ['happy', 'acoustic', 'playful'], 'животные', 'animals'),
    ('a quiet street of a small town', 2, ['chill', 'acoustic', 'lounge'], 'тихая улица', 'a quiet street'),
    ('a busy city street with cars and many people', 4, ['electronic', 'urban', 'groove'], 'город', 'the city'),
    ('people walking on a trail or a path in nature', 3, ['folk', 'acoustic', 'adventure'], 'прогулка', 'a walk'),
    ('friends talking and laughing together', 3, ['happy', 'positive', 'acoustic'], 'друзья', 'friends'),
    ('people eating in a cafe or a restaurant, food on a table', 2, ['jazz', 'lounge', 'chill'], 'кафе', 'a cafe'),
    ('a party, people dancing, a concert at night', 5, ['dance', 'electronic', 'party'], 'вечеринка', 'a party'),
    ('a view from a moving car, a road', 4, ['driving', 'rock', 'upbeat'], 'дорога', 'the road'),
    ('sport and fast action, running, jumping, climbing', 5, ['energetic', 'rock', 'epic'], 'спорт', 'sport'),
    ('children playing and having fun', 4, ['happy', 'upbeat', 'fun'], 'дети', 'children'),
    ('an amusement park ride, a roller coaster', 5, ['energetic', 'fun', 'electronic'], 'аттракционы', 'rides'),
    ('the inside of a room, a hotel or an apartment', 2, ['chill', 'lofi', 'soft'], 'в помещении', 'indoors'),
    ('a cable car or a view from a high place', 2, ['epic', 'cinematic', 'ambient'], 'вид сверху', 'a view from above'),
    ('a museum, old buildings and monuments', 2, ['classical', 'cinematic', 'calm'], 'архитектура', 'architecture'),
]
TEMPLATE = 'a photo of {}.'

model = AutoModel.from_pretrained(sys.argv[1]).eval()
proc = AutoProcessor.from_pretrained(sys.argv[1])
with torch.no_grad():
    tok = proc(text=[TEMPLATE.format(s[0]) for s in SCENES], padding='max_length', max_length=64, return_tensors='pt')
    te = model.get_text_features(**tok)
    te = getattr(te, 'pooler_output', te)
    te = torch.nn.functional.normalize(te.float(), dim=-1).numpy()
table = {
    'id': 'scene-v1', 'model': 'google/siglip2-base-patch16-224', 'template': TEMPLATE,
    'logitScale': round(float(model.logit_scale.exp().item()), 4),
    'scenes': [{'prompt': s[0], 'energy': s[1], 'tags': s[2], 'ru': s[3], 'en': s[4],
                'embedding': [round(float(v), 6) for v in te[i]]} for i, s in enumerate(SCENES)],
}
json.dump(table, open(sys.argv[2], 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
print(len(SCENES), 'scenes, scale', table['logitScale'])
