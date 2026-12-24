"""Turns u2netp.onnx into Subject.net, the small file that PhotoSubject reads.

    python convert.py u2netp.onnx ../../src/Studio.Art/Subject.net

u2netp.onnx: https://github.com/danielgatis/rembg/releases/tag/v0.0.0
SHA-256 309c8469258dda742793dce0ebea8e6dd393174f89934733ecc8b14c76f4ddd8 (U-2-Net, Apache-2.0)

The network only has convolutions, halvings, enlargements and additions. Joining channels is a list of inputs, and
the rectifier after a convolution is a mark on it. Weights are kept with half precision.
"""
import struct, sys
import numpy as np, onnx
from onnx import numpy_helper

SIDE = 320
graph = onnx.load(sys.argv[1]).graph
weights = {i.name: numpy_helper.to_array(i) for i in graph.initializer}
uses = {}
for node in graph.node:
    for name in node.input: uses.setdefault(name, []).append(node)
maker = {out: node for node in graph.node for out in node.output}
parts, shape, ids, ops = {}, {}, {}, []      # joined tensors, (channels, side), numbers, steps
first = next(i.name for i in graph.input if i.name not in weights)
last = graph.output[0].name

def number(name, channels, side):
    ids[name] = len(ids); shape[name] = (channels, side); parts[name] = [name]

def like(name):
    """The tensor whose size an enlargement copies: it is behind a chain of Shape, Gather, Concat..."""
    todo, seen = [name], set()
    found = set()
    while todo:
        at = todo.pop()
        if at in seen: continue
        seen.add(at)
        if at in parts:
            found.add(shape[parts[at][0]][1]); continue
        if at in maker: todo += list(maker[at].input)
    return found

number(first, 3, SIDE)
for node in graph.node:
    kind, out = node.op_type, node.output[0]
    a = {x.name: onnx.helper.get_attribute_value(x) for x in node.attribute}
    if kind == 'Conv':
        w, b = weights[node.input[1]], weights[node.input[2]]
        after = uses[out][0] if len(uses[out]) == 1 and uses[out][0].op_type == 'Relu' else None
        inputs = parts[node.input[0]]
        assert sum(shape[i][0] for i in inputs) == w.shape[1]
        number(out, w.shape[0], shape[inputs[0]][1])
        ops.append((0, inputs, out, (w.shape[2], a['dilations'][0], int(after is not None)), w, b))
        if after is not None: parts[after.output[0]] = [out]
    elif kind == 'Relu': assert node.output[0] in parts
    elif kind == 'Concat' and all(i in parts for i in node.input): parts[out] = [p for i in node.input for p in parts[i]]
    elif kind == 'MaxPool':
        inputs = parts[node.input[0]]; assert len(inputs) == 1
        c, s = shape[inputs[0]]; number(out, c, (s + 1) // 2); ops.append((1, inputs, out, (), None, None))
    elif kind == 'Resize':
        inputs = parts[node.input[0]]; assert len(inputs) == 1
        sizes = like(maker[node.input[3]].input[1]); assert len(sizes) == 1, sizes
        number(out, shape[inputs[0]][0], sizes.pop()); ops.append((2, inputs, out, (), None, None))
    elif kind == 'Add':
        inputs = [parts[i][0] for i in node.input]; assert all(len(parts[i]) == 1 for i in node.input)
        number(out, *shape[inputs[0]]); ops.append((3, inputs, out, (), None, None))
    elif kind == 'Sigmoid' and out == last:
        final = parts[node.input[0]][0]; break
ends = {}
for at, op in enumerate(ops):
    for i in op[1]: ends[i] = at
with open(sys.argv[2], 'wb') as f:
    f.write(b'CMN1' + struct.pack('<HH', len(ops), len(ids)))
    for at, (kind, inputs, out, extra, w, b) in enumerate(ops):
        done = [i for i in dict.fromkeys(inputs) if ends[i] == at and i != final]
        f.write(struct.pack('<BHHHB', kind, ids[out], shape[out][0], shape[out][1], len(inputs)) + b''.join(struct.pack('<H', ids[i]) for i in inputs))
        f.write(struct.pack('<B', len(done)) + b''.join(struct.pack('<H', ids[i]) for i in done))
        if kind == 0: f.write(struct.pack('<BBB', *extra) + b.astype('<f2').tobytes() + w.astype('<f2').tobytes())
macs = sum(op[4].size * shape[op[2]][1] ** 2 for op in ops if op[0] == 0)
print(len(ops), 'steps,', len(ids), 'tensors,', round(macs / 1e9, 1), 'thousand million products; last', ids[final], '=', len(ids) - 1)
