"""Bake the R1's six independently dimmable, neutral emission masks. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

OUTPUT = Path(__file__).resolve().parents[1] / "Assets/R1/Resources/R1/Studio"
SIZE = (1921, 819)
EXPORT = (961, 410)
PREFIX = "cabin-light-"


def blank():
    return Image.new("L", SIZE)


def stroke(points, width, strength, blur=0):
    plane = blank()
    ImageDraw.Draw(plane).line(points, fill=strength, width=width, joint="curve")
    return plane.filter(ImageFilter.GaussianBlur(blur)) if blur else plane


def strip(points):
    glow = stroke(points, 32, 62, 15)
    edge = stroke(points, 11, 115, 4)
    core = stroke(points, 3, 220, .7)
    return ImageChops.add(ImageChops.add(glow, edge), core)


def pool(box, strength, falloff):
    plane = blank()
    ImageDraw.Draw(plane).ellipse(box, fill=strength)
    return plane.filter(ImageFilter.GaussianBlur(falloff))


def masked(plane, polygon, feather):
    mask = blank()
    ImageDraw.Draw(mask).polygon(polygon, fill=255)
    return ImageChops.multiply(plane, mask.filter(ImageFilter.GaussianBlur(feather)))


def layer(*planes):
    combined = blank()
    for plane in planes:
        combined = ImageChops.add(combined, plane)
    return combined


def export(name, alpha):
    # Unity tints the neutral emission at runtime. The source cabin photograph stays untouched.
    image = Image.new("RGBA", EXPORT, "white")
    image.putalpha(alpha.resize(EXPORT, Image.Resampling.LANCZOS))
    image.save(OUTPUT / (PREFIX + name + ".png"), optimize=True)


# The ledge above the vents is continuous on either side of the steering wheel.
dash_left = [(308,357),(335,357),(355,357),(377,356)]
dash_middle = [(752,355),(815,355),(928,355),(1005,355),(1160,355),(1430,355),(1584,356),(1619,356)]
door_left = [(0,511),(15,502),(50,481),(100,455),(148,435),(202,414),(254,397),(288,386),(308,381)]
door_right = [(1611,382),(1657,396),(1710,413),(1764,434),(1813,454),(1870,482),(1909,505),(1920,513)]
export("dash", layer(strip(dash_left), strip(dash_middle)))
export("doors", layer(strip(door_left), strip(door_right)))
driver_well = [(332,504),(444,493),(533,549),(682,551),(719,492),(829,476),(807,685),(417,724),(328,664)]
passenger_well = [(1082,485),(1543,475),(1598,617),(1491,700),(1124,707),(1055,620)]
foot = layer(masked(pool((316,486,841,698),97,42), driver_well, 8),
             masked(pool((1050,501,1580,685),98,42), passenger_well, 10))
export("feet", foot)

driver_seat = [(107,818),(277,707),(420,677),(677,685),(784,746),(789,818)]
passenger_seat = [(1125,818),(1152,707),(1255,680),(1477,687),(1639,702),(1796,818)]
def reading_lamp(x, seat, box):
    source = pool((x-14,18,x+14,47),245,1.6)
    trim = pool((x-33,14,x+32,49),98,7)
    upholstery = masked(pool(box,86,58),seat,8)
    well = driver_well if x < 960 else passenger_well
    floor_box = (328,450,825,697) if x < 960 else (1080,466,1572,702)
    reflected = masked(pool(floor_box,40,66),well,12)
    return layer(source,trim,upholstery,reflected)

export("driver", reading_lamp(876,driver_seat,(276,640,815,945)))
export("passenger", reading_lamp(1044,passenger_seat,(1135,638,1657,945)))
courtesy = layer(foot.point(lambda value: round(value*.75)),
                 masked(pool((114,650,812,972),43,90),driver_seat,16),
                 masked(pool((1110,647,1770,980),43,90),passenger_seat,16),
                 pool((906,44,1017,48),142,3))
export("courtesy", courtesy)

# The wider desktop photograph sees the wheel and door cards from a different height.
# Register these independently; scaling the app preview's masks would paint the device glass.
SIZE, EXPORT, PREFIX = (1672, 941), (836, 471), "interior-light-"
left_dash = [(164,438),(178,441),(221,447),(275,451),(320,452),(365,453)]
right_dash = [(747,453),(805,454),(902,454),(1080,454),(1202,453),(1328,453),
              (1394,451),(1456,449),(1486,444),(1511,437)]
left_door = [(0,497),(10,493),(50,476),(90,460),(130,446),(159,437)]
right_door = [(1513,437),(1520,439),(1550,447),(1595,463),(1640,481),(1671,494)]
export("dash", layer(strip(left_dash), strip(right_dash)))
export("doors", layer(strip(left_door), strip(right_door)))

left_floor = [(259,710),(306,684),(338,710),(353,763),(426,793),(700,795),(769,757),
              (827,722),(850,779),(865,813),(811,800),(756,841),(386,838),(286,850),(262,810)]
right_floor = [(1153,548),(1331,541),(1396,523),(1407,591),(1391,716),(1416,783),
               (1422,813),(1393,844),(1250,845),(1212,810),(1171,820),(1155,749)]
feet = layer(masked(pool((210,664,870,867),112,44),left_floor,8),
             masked(pool((1134,552,1429,829),108,42),right_floor,8))
export("feet", feet)

left_seat = [(223,805),(329,789),(396,841),(724,832),(798,797),(850,807),(882,941),(279,941)]
right_seat = [(1182,823),(1241,805),(1311,850),(1387,847),(1444,800),(1504,800),(1452,941),(1190,941)]
def wide_reading(right):
    x = 983 if right else 708
    hood = [(620,0),(1055,0),(1022,28),(935,28),(884,31),(765,31),(660,29)]
    source = masked(layer(pool((x-10,15,x+10,22),156,2),pool((x-36,6,x+36,32),49,7)),hood,1)
    upholstery = masked(pool((1154,767,1517,1000) if right else (250,783,861,1000),87,58),
                        right_seat if right else left_seat,8)
    floor = masked(pool((1100,557,1494,824) if right else (209,668,862,865),45,46),
                   right_floor if right else left_floor,9)
    return layer(source,upholstery,floor)

export("driver", wide_reading(False))
export("passenger", wide_reading(True))
export("courtesy", layer(feet.point(lambda value: round(value * .76)),
                         masked(pool((241,746,846,1000),42,65),left_seat,10),
                         masked(pool((1160,748,1512,1004),46,62),right_seat,10),
                         masked(pool((804,20,869,24),65,3),[(768,4),(895,4),(895,28),(768,28)],1)))
