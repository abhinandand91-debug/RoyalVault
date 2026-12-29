"""Cuts static bold fonts for the Noir look out of the Playfair Display variable fonts, with lining digits.

Unity only draws a variable font's default weight. The result is a modified version under the SIL Open Font License, so
it carries its own name: the licence reserves "Playfair Display" for the originals.
Usage: python3 Tools/NoirArt/cut_fonts.py
"""
import os
import struct

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, 'Fonts')
OUTPUT = os.path.join(HERE, '../../Assets/RoyalVault/Fonts')
DIGITS = ['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine']
KEPT = ['OS/2', 'cmap', 'gasp', 'glyf', 'head', 'hhea', 'hmtx', 'loca', 'maxp', 'name', 'post', 'prep']


def unpack(fmt, data, offset=0):
    return struct.unpack_from('>' + fmt, data, offset)


def read_tables(data):
    count = unpack('H', data, 4)[0]
    tables = {}
    for index in range(count):
        tag, _, offset, length = unpack('4sIII', data, 12 + 16 * index)
        tables[tag.decode()] = data[offset:offset + length]
    return tables


def parse_simple(glyph, contours):
    ends = list(unpack(f'{contours}H', glyph, 10))
    position = 10 + 2 * contours
    position += 2 + unpack('H', glyph, position)[0]
    total = ends[-1] + 1
    flags = []
    while len(flags) < total:
        flag = glyph[position]
        position += 1
        flags.append(flag)
        if flag & 8:
            flags.extend([flag] * glyph[position])
            position += 1
    axes = []
    for short, same in ((2, 16), (4, 32)):
        value = 0
        values = []
        for flag in flags:
            if flag & short:
                value += glyph[position] if flag & same else -glyph[position]
                position += 1
            elif not flag & same:
                value += unpack('h', glyph, position)[0]
                position += 2
            values.append(value)
        axes.append(values)
    return ends, [flag & 1 for flag in flags], list(zip(*axes))


def parse_components(glyph):
    position = 10
    parts = []
    while True:
        flags, index = unpack('HH', glyph, position)
        position += 4
        assert flags & 2, 'components placed by points are not supported'
        size = 4 if flags & 1 else 2
        offset = unpack('hh' if flags & 1 else 'bb', glyph, position)
        position += size
        extra = 8 if flags & 0x80 else 4 if flags & 0x40 else 2 if flags & 8 else 0
        parts.append((flags, index, offset, glyph[position:position + extra]))
        position += extra
        if not flags & 0x20:
            return parts


def read_points(data, position):
    count = data[position]
    position += 1
    if count == 0:
        return None, position
    if count & 0x80:
        count = (count & 0x7F) << 8 | data[position]
        position += 1
    points = []
    value = 0
    while len(points) < count:
        control = data[position]
        position += 1
        for _ in range((control & 0x7F) + 1):
            if control & 0x80:
                value += unpack('H', data, position)[0]
                position += 2
            else:
                value += data[position]
                position += 1
            points.append(value)
    return points, position


def read_deltas(data, position, count):
    deltas = []
    while len(deltas) < count:
        control = data[position]
        position += 1
        run = (control & 0x3F) + 1
        if control & 0x80:
            deltas.extend([0] * run)
        elif control & 0x40:
            deltas.extend(unpack(f'{run}h', data, position))
            position += 2 * run
        else:
            deltas.extend(unpack(f'{run}b', data, position))
            position += run
    return deltas, position


def region_scalar(weight, peak, start, end):
    if peak == 0 or weight == peak:
        return 1.0
    if weight <= start or weight >= end:
        return 0.0
    return (weight - start) / (peak - start) if weight < peak else (end - weight) / (end - peak)


def variations(gvar, glyph_index, weight, point_count):
    """The (scalar, points, x deltas, y deltas) of each region that touches this weight."""
    axes, shared_count, shared_offset, _, flags, data_offset = unpack('HHIHHI', gvar, 4)
    assert axes == 1
    if flags & 1:
        start, end = unpack('II', gvar, 20 + 4 * glyph_index)
    else:
        start, end = (2 * value for value in unpack('HH', gvar, 20 + 2 * glyph_index))
    data = gvar[data_offset + start:data_offset + end]
    if not data:
        return
    count, serialized = unpack('HH', data)
    header = 4
    shared_points = None
    if count & 0x8000:
        shared_points, serialized = read_points(data, serialized)
    for _ in range(count & 0x0FFF):
        size, index = unpack('HH', data, header)
        header += 4
        if index & 0x8000:
            peak = unpack('h', data, header)[0] / 16384
            header += 2
        else:
            peak = unpack('h', gvar, shared_offset + 2 * (index & 0x0FFF))[0] / 16384
        first, last = min(peak, 0), max(peak, 0)
        if index & 0x4000:
            first, last = (value / 16384 for value in unpack('hh', data, header))
            header += 4
        position = serialized
        points = shared_points
        if index & 0x2000:
            points, position = read_points(data, position)
        touched = point_count if points is None else len(points)
        across, position = read_deltas(data, position, touched)
        down, position = read_deltas(data, position, touched)
        serialized += size
        scalar = region_scalar(weight, peak, first, last)
        if scalar:
            yield scalar, points, across, down


def interpolate(values, deltas, touched, first, last):
    """Fills in the points a region leaves out, contour by contour (the gvar table's IUP rule)."""
    known = [index for index in range(first, last + 1) if index in touched]
    if not known:
        return
    for place, before in enumerate(known):
        after = known[(place + 1) % len(known)]
        index = before
        while True:
            index = first if index == last else index + 1
            if index == after:
                break
            low, high = sorted((before, after), key=lambda point: values[point])
            if values[index] <= values[low]:
                deltas[index] = deltas[low] if values[low] != values[high] or deltas[low] == deltas[high] else 0
            elif values[index] >= values[high]:
                deltas[index] = deltas[high]
            else:
                share = (values[index] - values[low]) / (values[high] - values[low])
                deltas[index] = deltas[low] + share * (deltas[high] - deltas[low])


def moved(points, ends, gvar, glyph_index, weight, simple):
    totals = [[0.0, 0.0] for _ in points]
    for scalar, touched, across, down in variations(gvar, glyph_index, weight, len(points)):
        for axis, given in enumerate((across, down)):
            if touched is None:
                deltas = list(given)
            else:
                deltas = [0.0] * len(points)
                for point, delta in zip(touched, given):
                    deltas[point] = delta
                if simple:
                    known = set(touched)
                    first = 0
                    for last in ends:
                        interpolate([point[axis] for point in points], deltas, known, first, last)
                        first = last + 1
            for index, delta in enumerate(deltas):
                totals[index][axis] += scalar * delta
    return [(round(x + dx), round(y + dy)) for (x, y), (dx, dy) in zip(points, totals)]


def pack_simple(points, ends, on_curve):
    xs = [point[0] for point in points]
    ys = [point[1] for point in points]
    data = struct.pack('>hhhhh', len(ends), min(xs), min(ys), max(xs), max(ys))
    data += struct.pack(f'>{len(ends)}HH', *ends, 0) + bytes(on_curve)
    for values in (xs, ys):
        previous = 0
        for value in values:
            data += struct.pack('>h', value - previous)
            previous = value
    return data, (min(xs), min(ys), max(xs), max(ys))


def pack_components(parts, offsets, box):
    data = struct.pack('>hhhhh', -1, *box)
    for (flags, index, _, extra), offset in zip(parts, offsets):
        # word offsets, and no hinting instructions
        data += struct.pack('>HHhh', (flags | 1) & ~0x100, index, *offset) + extra
    return data


def glyph_names(post):
    count = unpack('H', post, 32)[0]
    indexes = unpack(f'{count}H', post, 34)
    position = 34 + 2 * count
    names = []
    while position < len(post):
        length = post[position]
        names.append(post[position + 1:position + 1 + length].decode('latin1'))
        position += 1 + length
    return [names[index - 258] if index >= 258 else None for index in indexes]


def character_map(cmap):
    for index in range(unpack('H', cmap, 2)[0]):
        platform, encoding, offset = unpack('HHI', cmap, 4 + 8 * index)
        if unpack('H', cmap, offset)[0] == 4 and platform == 3:
            segments = unpack('H', cmap, offset + 6)[0] // 2
            ends = unpack(f'{segments}H', cmap, offset + 14)
            starts = unpack(f'{segments}H', cmap, offset + 16 + 2 * segments)
            steps = unpack(f'{segments}h', cmap, offset + 16 + 4 * segments)
            ranges_at = offset + 16 + 6 * segments
            ranges = unpack(f'{segments}H', cmap, ranges_at)
            characters = {}
            for segment in range(segments):
                for code in range(starts[segment], ends[segment] + 1):
                    if code == 0xFFFF:
                        continue
                    if ranges[segment] == 0:
                        glyph = (code + steps[segment]) & 0xFFFF
                    else:
                        glyph = unpack('H', cmap, ranges_at + 2 * segment + ranges[segment] + 2 * (code - starts[segment]))[0]
                        glyph = (glyph + steps[segment]) & 0xFFFF if glyph else 0
                    if glyph:
                        characters[code] = glyph
            return characters
    raise ValueError('no Unicode character map')


def pack_character_map(characters):
    groups = [(code, code, glyph) for code, glyph in sorted(characters.items())]
    table = struct.pack('>HHIII', 12, 0, 16 + 12 * len(groups), 0, len(groups))
    table += b''.join(struct.pack('>III', *group) for group in groups)
    codes = sorted(characters)
    segments = len(codes) + 1
    power = 1
    while power * 2 <= segments:
        power *= 2
    ends = codes + [0xFFFF]
    steps = [(characters[code] - code) & 0xFFFF for code in codes] + [1]
    basic = struct.pack('>HHHHHHH', 4, 16 + 8 * segments, 0, segments * 2, power * 2, power.bit_length() - 1, (segments - power) * 2)
    basic += struct.pack(f'>{segments}HH{segments}H{segments}H{segments}H', *ends, 0, *ends, *steps, *([0] * segments))
    header = struct.pack('>HHHHIHHI', 0, 2, 3, 1, 20, 3, 10, 20 + len(basic))
    return header + basic + table


def pack_names(old, family, style):
    texts = {1: family, 2: 'Regular', 3: family + ' ' + style, 4: family, 5: 'Version 1.0', 6: family.replace(' ', '') + '-Regular'}
    texts[13] = 'This Font Software is licensed under the SIL Open Font License, Version 1.1.'
    texts[14] = 'https://openfontlicense.org'
    texts[10] = 'A static cut of an OFL typeface with lining digits, made for Royal Vault.'
    _, count, strings = unpack('HHH', old)
    for index in range(count):
        platform, _, language, name, length, offset = unpack('HHHHHH', old, 6 + 12 * index)
        if platform == 3 and name == 0:
            texts[0] = old[strings + offset:strings + offset + length].decode('utf-16-be')
    records = b''
    storage = b''
    for name, text in sorted(texts.items()):
        encoded = text.encode('utf-16-be')
        records += struct.pack('>HHHHHH', 3, 1, 0x409, name, len(encoded), len(storage))
        storage += encoded
    return struct.pack('>HHH', 0, len(texts), 6 + len(records)) + records + storage


def checksum(data):
    data += b'\0' * (-len(data) % 4)
    return sum(unpack(f'{len(data) // 4}I', data)) & 0xFFFFFFFF


def pack_font(tables):
    count = len(tables)
    power = 1
    while power * 2 <= count:
        power *= 2
    head = struct.pack('>IHHHH', 0x00010000, count, power * 16, power.bit_length() - 1, (count - power) * 16)
    offset = 12 + 16 * count
    directory = b''
    body = b''
    for tag, data in sorted(tables.items()):
        directory += struct.pack('>4sIII', tag.encode(), checksum(data), offset + len(body), len(data))
        body += data + b'\0' * (-len(data) % 4)
    font = bytearray(head + directory + body)
    position = font.find(tables['head'], 12 + 16 * count)
    struct.pack_into('>I', font, position + 8, (0xB1B0AFBA - checksum(bytes(font))) & 0xFFFFFFFF)
    return bytes(font)


def cut(source, target, family, weight):
    with open(os.path.join(SOURCE, source), 'rb') as file:
        tables = read_tables(file.read())
    normal = (weight - 400) / 500
    count = unpack('H', tables['maxp'], 4)[0]
    long_offsets = unpack('h', tables['head'], 50)[0]
    offsets = unpack(f'{count + 1}I', tables['loca']) if long_offsets else [2 * value for value in unpack(f'{count + 1}H', tables['loca'])]
    metric_count = unpack('H', tables['hhea'], 34)[0]
    metrics = [unpack('Hh', tables['hmtx'], 4 * min(index, metric_count - 1)) for index in range(count)]
    glyphs, boxes, widths = [], {}, []
    waiting = []
    for index in range(count):
        glyph = tables['glyf'][offsets[index]:offsets[index + 1]]
        width, bearing = metrics[index]
        contours = unpack('h', glyph)[0] if glyph else 0
        left = (unpack('h', glyph, 2)[0] if glyph else 0) - bearing
        phantom = [(left, 0), (left + width, 0), (0, 0), (0, 0)]
        if contours > 0:
            ends, on_curve, points = parse_simple(glyph, contours)
            placed = moved(points + phantom, ends, tables['gvar'], index, normal, True)
            shift = -placed[-4][0]
            outline = [(x + shift, y) for x, y in placed[:-4]]
            data, boxes[index] = pack_simple(outline, ends, on_curve)
        elif contours < 0:
            parts = parse_components(glyph)
            placed = moved([part[2] for part in parts] + phantom, [], tables['gvar'], index, normal, False)
            shift = -placed[-4][0]
            data = None
            waiting.append((index, parts, [(x + shift, y) for x, y in placed[:-4]]))
        else:
            placed = moved(phantom, [], tables['gvar'], index, normal, False)
            data = b''
        glyphs.append(data)
        widths.append(max(0, placed[-3][0] - placed[-4][0]))
    # a composite's box needs its parts' boxes, which may be composites too
    while waiting:
        ready = [entry for entry in waiting if all(part[1] in boxes or not glyphs[part[1]] and glyphs[part[1]] is not None for part in entry[1])]
        assert ready, 'composites refer to each other'
        for index, parts, places in ready:
            corners = []
            for (_, part, _, _), (x, y) in zip(parts, places):
                if part in boxes:
                    box = boxes[part]
                    corners.append((box[0] + x, box[1] + y, box[2] + x, box[3] + y))
            boxes[index] = (min(box[0] for box in corners), min(box[1] for box in corners), max(box[2] for box in corners), max(box[3] for box in corners))
            glyphs[index] = pack_components(parts, places, boxes[index])
        waiting = [entry for entry in waiting if glyphs[entry[0]] is None]

    outlines, places = b'', [0]
    for data in glyphs:
        outlines += data + b'\0' * (-len(data) % 4)
        places.append(len(outlines))
    names = glyph_names(tables['post'])
    characters = character_map(tables['cmap'])
    for value, digit in enumerate(DIGITS):
        lining = next(name for name in (digit + '.lf', digit + '.lnum') if name in names)
        characters[ord('0') + value] = names.index(lining)

    result = {tag: tables[tag] for tag in KEPT if tag in tables}
    result['glyf'] = outlines
    result['loca'] = struct.pack(f'>{count + 1}I', *places)
    result['hmtx'] = b''.join(struct.pack('>Hh', width, boxes[index][0] if index in boxes else 0) for index, width in enumerate(widths))
    result['cmap'] = pack_character_map(characters)
    result['name'] = pack_names(tables['name'], family, 'Regular')
    result['post'] = struct.pack('>I', 0x00030000) + tables['post'][4:32]
    head = bytearray(tables['head'])
    struct.pack_into('>I', head, 8, 0)
    struct.pack_into('>hhhh', head, 36, *(pick(box[side] for box in boxes.values()) for side, pick in enumerate((min, min, max, max))))
    struct.pack_into('>h', head, 50, 1)
    result['head'] = bytes(head)
    hhea = bytearray(tables['hhea'])
    struct.pack_into('>H', hhea, 10, max(widths))
    struct.pack_into('>H', hhea, 34, count)
    result['hhea'] = bytes(hhea)
    os2 = bytearray(tables['OS/2'])
    struct.pack_into('>H', os2, 4, weight)
    result['OS/2'] = bytes(os2)
    with open(os.path.join(OUTPUT, target), 'wb') as file:
        file.write(pack_font(result))
    print(target, count, 'glyphs')


cut('PlayfairDisplay.ttf', 'RivieraDisplay-Bold.ttf', 'Riviera Display Bold', 700)
cut('PlayfairDisplay-Italic.ttf', 'RivieraDisplay-ExtraBoldItalic.ttf', 'Riviera Display ExtraBold Italic', 800)
