FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");
import(path : "onshape/std/cosmeticThreadUtils.fs", version : "2960.0");

// 10 mm slotted aluminum beam kit: beams, flat brackets, corner bracket, square head bolt and nut.
//
// Where each part sits relative to the selected point:
//   beam           - centered on the point, running along +Z
//   flat brackets  - center of the corner hole on the point, underside on Z = 0
//   corner bracket - outside corner on the point, legs along +X and +Z, centered on Y
//   bolt           - underside of head on the point, shank towards -Z
//   nut            - centered on the point, Z = 0 to thickness

export enum BeamKitItem
{
    annotation { "Name" : "Beam" }
    BEAM,
    annotation { "Name" : "Right angle bracket" }
    RIGHT_ANGLE,
    annotation { "Name" : "90 degree bracket" }
    BRACKET_90,
    annotation { "Name" : "60 degree bracket" }
    BRACKET_60,
    annotation { "Name" : "45 degree bracket" }
    BRACKET_45,
    annotation { "Name" : "Corner bracket" }
    CORNER,
    annotation { "Name" : "M3 x 6 square head bolt" }
    BOLT,
    annotation { "Name" : "M3 hex nut" }
    NUT,
    annotation { "Name" : "Entire kit" }
    KIT
}

export enum BeamKitLength
{
    annotation { "Name" : "40 mm" }
    L40,
    annotation { "Name" : "60 mm" }
    L60,
    annotation { "Name" : "100 mm" }
    L100,
    annotation { "Name" : "150 mm" }
    L150,
    annotation { "Name" : "200 mm" }
    L200,
    annotation { "Name" : "300 mm" }
    L300
}

const BEAM_LENGTHS = {
        BeamKitLength.L40 : 40,
        BeamKitLength.L60 : 60,
        BeamKitLength.L100 : 100,
        BeamKitLength.L150 : 150,
        BeamKitLength.L200 : 200,
        BeamKitLength.L300 : 300
    };

// All dimensions below are in millimeters.

// One quarter of the beam cross-section, clockwise from the top slot. Each corner is [x, y, radius].
const BEAM_QUARTER = [
        [0.98, 2, 0],
        [3.11, 4, 0.127],
        [1.5, 4, 0.25],
        [1.5, 5, 0.25],
        [5, 5, 0.25],
        [5, 1.5, 0.25],
        [4, 1.5, 0.25],
        [4, 3.11, 0.127],
        [2, 0.98, 0]
    ];
const BEAM_BORE = 2.5; // diameter

const PLATE_THICKNESS = 1.5;
const PLATE_HOLE = 3; // diameter

// Flat brackets. Outline corners are [x, y, radius] and holes are [x, y], from the center of the corner hole.
const FLAT_BRACKETS = {
        BeamKitItem.RIGHT_ANGLE : {
            "name" : "Right angle bracket",
            "outline" : [[-5, -5, 0], [25, -5, 0], [25, 5, 0], [5, 5, 1], [5, 25, 0], [-5, 25, 0]],
            "holes" : [[0, 0], [10, 0], [20, 0], [0, 10], [0, 20]]
        },
        BeamKitItem.BRACKET_90 : {
            "name" : "90 degree bracket",
            "outline" : [[-5, -5, 0], [15, -5, 0], [15, 5, 0], [5, 5, 1], [5, 25, 0], [-5, 25, 0]],
            "holes" : [[0, 0], [10, 0], [0, 10], [0, 20]]
        },
        BeamKitItem.BRACKET_60 : {
            "name" : "60 degree bracket",
            "outline" : [[-5, -5, 0], [15, -5, 0], [15, 5, 0], [6.03, 5, 2.7], [15, 20.53, 0], [6.34, 25.53, 0], [-5, 5.89, 0]],
            "holes" : [[0, 0], [10, 0], [4.3, 12], [8.2, 18.75]]
        },
        BeamKitItem.BRACKET_45 : {
            "name" : "45 degree bracket",
            "outline" : [[-5, -5, 0], [15, -5, 0], [15, 5, 0], [1.87, 5, 2.2], [15.87, 19, 5], [8.8, 26.07, 5], [-5, 12.27, 0]],
            "holes" : [[0, 0], [10, 0], [1.7, 12], [8.8, 19]]
        }
    };

// Corner bracket: an L in the XZ plane, bent from 10 mm wide plate.
const CORNER_WIDTH = 10;
const CORNER_OUTLINE = [[0, 0, 3], [32.6, 0, 0], [32.6, 1.5, 0], [1.5, 1.5, 1.5], [1.5, 32.6, 0], [0, 32.6, 0]];
const CORNER_HOLES = [17.6, 27.6]; // distance along each leg from the outside corner

const BOLT_LENGTH = 6;
const BOLT_DIAMETER = 3;
const BOLT_TIP_CHAMFER = 0.1;
const BOLT_HEAD_WIDTH = 5.4;
const BOLT_HEAD_RADIUS = 1.3;
const BOLT_HEAD_HEIGHT = 1.5;
const BOLT_HEAD_TOP = 1.5; // width of the flat top the head slopes up to
const BOLT_HEAD_SLOPE = 29; // degrees from flat
const BOLT_HEX_KEY = 2;
const BOLT_SOCKET_DEPTH = 1;

const NUT_WIDTH = 5.5;
const NUT_HEIGHT = 2.4;
const NUT_BORE = 2.5;

const M3_PITCH = 0.5;

annotation { "Feature Type Name" : "10 mm beam kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates 10 mm slotted beams with matching brackets, bolts and nuts." }
export const beamKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item" }
        definition.item is BeamKitItem;

        if (definition.item == BeamKitItem.BEAM)
        {
            annotation { "Name" : "Length", "Default" : BeamKitLength.L100 }
            definition.beamLength is BeamKitLength;
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Rotation" }
        isAngle(definition.rotation, ANGLE_360_ZERO_DEFAULT_BOUNDS);

        annotation { "Name" : "Cosmetic threads", "Default" : true }
        definition.cosmeticThreads is boolean;
    }
    {
        const locations = getBeamKitLocations(context, definition.locations, definition.flip, definition.rotation);
        const parts = getBeamKitParts(definition);

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(parts); j += 1)
            {
                const part = parts[j];
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(part.x, part.y, 0) * millimeter);
                buildBeamKitPart(context, id + ("location" ~ i) + ("part" ~ j), part, cSys, definition.cosmeticThreads);
            }
        }

        const itemName = definition.item == BeamKitItem.KIT ? "10 mm beam kit" : parts[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    });

// Returns the list of parts to build at each location.
function getBeamKitParts(definition is map) returns array
{
    if (definition.item == BeamKitItem.BEAM)
    {
        return [makeBeamKitPart(BeamKitItem.BEAM, BEAM_LENGTHS[definition.beamLength], 0, 0)];
    }
    if (definition.item != BeamKitItem.KIT)
    {
        return [makeBeamKitPart(definition.item, 0, 0, 0)];
    }

    // One of each part: a row of beams, a row of brackets, then the bolt and nut.
    var parts = [];
    const lengths = [40, 60, 100, 150, 200, 300];
    for (var i = 0; i < size(lengths); i += 1)
    {
        parts = append(parts, makeBeamKitPart(BeamKitItem.BEAM, lengths[i], i * 15, 0));
    }
    const brackets = [BeamKitItem.RIGHT_ANGLE, BeamKitItem.BRACKET_90, BeamKitItem.BRACKET_60,
            BeamKitItem.BRACKET_45, BeamKitItem.CORNER];
    for (var i = 0; i < size(brackets); i += 1)
    {
        parts = append(parts, makeBeamKitPart(brackets[i], 0, i * 35, -45));
    }
    parts = append(parts, makeBeamKitPart(BeamKitItem.BOLT, 0, 0, -65));
    parts = append(parts, makeBeamKitPart(BeamKitItem.NUT, 0, 15, -65));
    return parts;
}

function makeBeamKitPart(item is BeamKitItem, length is number, x is number, y is number) returns map
{
    var name;
    if (item == BeamKitItem.BEAM)
    {
        name = "10 mm beam, " ~ length ~ " mm";
    }
    else if (item == BeamKitItem.CORNER)
    {
        name = "Corner bracket";
    }
    else if (item == BeamKitItem.BOLT)
    {
        name = "M3 x 6 square head bolt";
    }
    else if (item == BeamKitItem.NUT)
    {
        name = "M3 hex nut";
    }
    else
    {
        name = FLAT_BRACKETS[item].name;
    }
    return { "item" : item, "length" : length, "x" : x, "y" : y, "name" : name };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getBeamKitLocations(context is Context, selection is Query, flip is boolean, rotation is ValueWithUnits) returns array
{
    var locations = [];
    for (var entity in evaluateQuery(context, selection))
    {
        var cSys;
        if (isQueryEmpty(context, qBodyType(entity, BodyType.MATE_CONNECTOR)))
        {
            const sketchPlane = evOwnerSketchPlane(context, { "entity" : entity });
            const point = evVertexPoint(context, { "vertex" : entity });
            cSys = coordSystem(point, sketchPlane.x, sketchPlane.normal);
        }
        else
        {
            cSys = evMateConnector(context, { "mateConnector" : entity });
        }
        locations = append(locations, cSys);
    }

    if (size(locations) == 0)
    {
        locations = [WORLD_COORD_SYSTEM];
    }

    for (var i = 0; i < size(locations); i += 1)
    {
        var cSys = locations[i];
        if (flip)
        {
            cSys = coordSystem(cSys.origin, cSys.xAxis, -cSys.zAxis);
        }
        const xAxis = cos(rotation) * cSys.xAxis + sin(rotation) * yAxis(cSys);
        locations[i] = coordSystem(cSys.origin, xAxis, cSys.zAxis);
    }
    return locations;
}

// Builds one part at the world origin, moves it into place and sets its properties.
function buildBeamKitPart(context is Context, id is Id, part is map, cSys is CoordSystem, cosmeticThreads is boolean)
{
    const item = part.item;
    if (item == BeamKitItem.BEAM)
    {
        buildBeam(context, id, part.length);
    }
    else if (item == BeamKitItem.CORNER)
    {
        buildCornerBracket(context, id);
    }
    else if (item == BeamKitItem.BOLT)
    {
        buildSquareHeadBolt(context, id);
    }
    else if (item == BeamKitItem.NUT)
    {
        buildHexNut(context, id);
    }
    else
    {
        buildFlatBracket(context, id, FLAT_BRACKETS[item]);
    }

    // The build functions delete their sketches and use up their cutting tools, so one solid is left.
    const body = qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID);
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    if (cosmeticThreads && item == BeamKitItem.BOLT)
    {
        addBeamKitThreads(context, id, cSys, BOLT_DIAMETER, -BOLT_LENGTH, BOLT_LENGTH);
    }
    else if (cosmeticThreads && item == BeamKitItem.NUT)
    {
        addBeamKitThreads(context, id, cSys, NUT_BORE, 0, NUT_HEIGHT);
    }

    const isBeam = item == BeamKitItem.BEAM;
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : part.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE,
                "value" : isBeam ? color(0.1, 0.1, 0.11) : color(0.75, 0.75, 0.77) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : isBeam ? material("Aluminum 6063-T5", 2.7 * gram / centimeter ^ 3) :
                    material("Stainless steel", 8 * gram / centimeter ^ 3) });
}

function buildBeam(context is Context, id is Id, length is number)
{
    // Repeat the quarter profile clockwise around the center.
    var outline = [];
    for (var quarter = 0; quarter < 4; quarter += 1)
    {
        for (var corner in BEAM_QUARTER)
        {
            var x = corner[0];
            var y = corner[1];
            for (var turn = 0; turn < quarter; turn += 1)
            {
                const oldX = x;
                x = y;
                y = -oldX;
            }
            outline = append(outline, [x, y, corner[2]]);
        }
    }

    const profile = newSketchOnPlane(context, id + "profile", { "sketchPlane" : XY_PLANE });
    drawOutline(profile, "outline", outline);
    drawHoles(profile, [[0, 0]], BEAM_BORE);
    skSolve(profile);
    extrudeSketch(context, id, "profile", "body", Z_DIRECTION, length);
}

function buildFlatBracket(context is Context, id is Id, bracket is map)
{
    const profile = newSketchOnPlane(context, id + "profile", { "sketchPlane" : XY_PLANE });
    drawOutline(profile, "outline", bracket.outline);
    drawHoles(profile, bracket.holes, PLATE_HOLE);
    skSolve(profile);
    extrudeSketch(context, id, "profile", "body", Z_DIRECTION, PLATE_THICKNESS);
}

function buildCornerBracket(context is Context, id is Id)
{
    // Side profile: sketch X = world X, sketch Y = world Z.
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(vector(0, CORNER_WIDTH / 2, 0) * millimeter, -Y_DIRECTION, X_DIRECTION)
            });
    drawOutline(profile, "outline", CORNER_OUTLINE);
    skSolve(profile);
    extrudeSketch(context, id, "profile", "body", -Y_DIRECTION, CORNER_WIDTH);

    var holesAlongX = [];
    var holesAlongZ = [];
    for (var distance in CORNER_HOLES)
    {
        holesAlongX = append(holesAlongX, [distance, 0]);
        holesAlongZ = append(holesAlongZ, [0, distance]);
    }

    // The hole cutters start 1 mm outside the plate and run 1 mm past it.
    const cutDepth = PLATE_THICKNESS + 2;
    const sketchA = newSketchOnPlane(context, id + "holesA", {
                "sketchPlane" : plane(vector(0, 0, -1) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    drawHoles(sketchA, holesAlongX, PLATE_HOLE);
    skSolve(sketchA);
    extrudeSketch(context, id, "holesA", "cutterA", Z_DIRECTION, cutDepth);

    // Sketch X = world Y, sketch Y = world Z.
    const sketchB = newSketchOnPlane(context, id + "holesB", {
                "sketchPlane" : plane(vector(-1, 0, 0) * millimeter, X_DIRECTION, Y_DIRECTION)
            });
    drawHoles(sketchB, holesAlongZ, PLATE_HOLE);
    skSolve(sketchB);
    extrudeSketch(context, id, "holesB", "cutterB", X_DIRECTION, cutDepth);

    subtractBodies(context, id + "cut", id + "body", [id + "cutterA", id + "cutterB"]);
}

function buildSquareHeadBolt(context is Context, id is Id)
{
    // Head: a rounded square block with four sloped faces cut into the top.
    const half = BOLT_HEAD_WIDTH / 2;
    const headSketch = newSketchOnPlane(context, id + "headSketch", { "sketchPlane" : XY_PLANE });
    drawOutline(headSketch, "outline", [
                [-half, -half, BOLT_HEAD_RADIUS],
                [half, -half, BOLT_HEAD_RADIUS],
                [half, half, BOLT_HEAD_RADIUS],
                [-half, half, BOLT_HEAD_RADIUS]
            ]);
    skSolve(headSketch);
    extrudeSketch(context, id, "headSketch", "head", Z_DIRECTION, BOLT_HEAD_HEIGHT);

    const slopeSketchA = newSketchOnPlane(context, id + "slopesA", {
                "sketchPlane" : plane(vector(0, 5, 0) * millimeter, -Y_DIRECTION, X_DIRECTION)
            });
    drawHeadSlopes(slopeSketchA);
    skSolve(slopeSketchA);
    extrudeSketch(context, id, "slopesA", "slopeCutterA", -Y_DIRECTION, 10);

    const slopeSketchB = newSketchOnPlane(context, id + "slopesB", {
                "sketchPlane" : plane(vector(-5, 0, 0) * millimeter, X_DIRECTION, Y_DIRECTION)
            });
    drawHeadSlopes(slopeSketchB);
    skSolve(slopeSketchB);
    extrudeSketch(context, id, "slopesB", "slopeCutterB", X_DIRECTION, 10);

    // Hex socket: starts at the socket floor and runs out past the top of the head.
    const socketSketch = newSketchOnPlane(context, id + "socketSketch", {
                "sketchPlane" : plane(vector(0, 0, BOLT_HEAD_HEIGHT - BOLT_SOCKET_DEPTH) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    skRegularPolygon(socketSketch, "hex", {
                "center" : vector(0, 0) * millimeter,
                "firstVertex" : vector(0, BOLT_HEX_KEY / sqrt(3)) * millimeter,
                "sides" : 6
            });
    skSolve(socketSketch);
    extrudeSketch(context, id, "socketSketch", "socketCutter", Z_DIRECTION, BOLT_SOCKET_DEPTH + 1);

    // Cut the slopes one direction at a time: the two pairs of cutters overlap at the head's corners.
    subtractBodies(context, id + "cutA", id + "head", [id + "slopeCutterA"]);
    subtractBodies(context, id + "cutB", id + "head", [id + "slopeCutterB"]);
    subtractBodies(context, id + "cutSocket", id + "head", [id + "socketCutter"]);

    // Shank, revolved so the tip chamfer is included.
    const radius = BOLT_DIAMETER / 2;
    const shankSketch = newSketchOnPlane(context, id + "shankSketch", {
                "sketchPlane" : plane(WORLD_ORIGIN, -Y_DIRECTION, X_DIRECTION)
            });
    drawOutline(shankSketch, "outline", [
                [0, -BOLT_LENGTH, 0],
                [radius - BOLT_TIP_CHAMFER, -BOLT_LENGTH, 0],
                [radius, BOLT_TIP_CHAMFER - BOLT_LENGTH, 0],
                [radius, 0, 0],
                [0, 0, 0]
            ]);
    skSolve(shankSketch);
    opRevolve(context, id + "shank", {
                "entities" : qSketchRegion(id + "shankSketch"),
                "axis" : line(WORLD_ORIGIN, Z_DIRECTION),
                "angleForward" : 360 * degree
            });
    opDeleteBodies(context, id + "shankCleanUp", { "entities" : qCreatedBy(id + "shankSketch", EntityType.BODY) });

    opBoolean(context, id + "join", {
                "tools" : qUnion([qCreatedBy(id + "head", EntityType.BODY), qCreatedBy(id + "shank", EntityType.BODY)]),
                "operationType" : BooleanOperationType.UNION
            });
}

// Draws the two regions to cut away so the bolt head slopes down to the left and right of its flat top.
function drawHeadSlopes(sketch is Sketch)
{
    const inner = BOLT_HEAD_TOP / 2;
    const outer = 4; // safely outside the head
    const outerHeight = BOLT_HEAD_HEIGHT - (outer - inner) * tan(BOLT_HEAD_SLOPE * degree);
    const above = BOLT_HEAD_HEIGHT + 1;
    drawOutline(sketch, "right", [[inner, BOLT_HEAD_HEIGHT, 0], [outer, outerHeight, 0], [outer, above, 0], [inner, above, 0]]);
    drawOutline(sketch, "left", [[-inner, BOLT_HEAD_HEIGHT, 0], [-outer, outerHeight, 0], [-outer, above, 0], [-inner, above, 0]]);
}

function buildHexNut(context is Context, id is Id)
{
    const profile = newSketchOnPlane(context, id + "profile", { "sketchPlane" : XY_PLANE });
    skRegularPolygon(profile, "hex", {
                "center" : vector(0, 0) * millimeter,
                "firstVertex" : vector(NUT_WIDTH / sqrt(3), 0) * millimeter,
                "sides" : 6
            });
    drawHoles(profile, [[0, 0]], NUT_BORE);
    skSolve(profile);
    extrudeSketch(context, id, "profile", "body", Z_DIRECTION, NUT_HEIGHT);
}

// Draws a closed outline from corners given as [x, y, radius]. Corners with a radius are rounded.
function drawOutline(sketch is Sketch, name is string, corners is array)
{
    const count = size(corners);
    var starts = [];
    var ends = [];
    for (var i = 0; i < count; i += 1)
    {
        const corner = vector(corners[i][0], corners[i][1]);
        const radius = corners[i][2];
        if (radius == 0)
        {
            starts = append(starts, corner);
            ends = append(ends, corner);
            continue;
        }

        const previous = corners[(i + count - 1) % count];
        const next = corners[(i + 1) % count];
        const toPrevious = normalize(vector(previous[0], previous[1]) - corner);
        const toNext = normalize(vector(next[0], next[1]) - corner);
        const halfAngle = acos(dot(toPrevious, toNext)) / 2;
        const tangentDistance = radius / tan(halfAngle);
        const bisector = normalize(toPrevious + toNext);

        const arcStart = corner + toPrevious * tangentDistance;
        const arcMiddle = corner + bisector * (radius / sin(halfAngle) - radius);
        const arcEnd = corner + toNext * tangentDistance;
        skArc(sketch, name ~ "Arc" ~ i, {
                    "start" : arcStart * millimeter,
                    "mid" : arcMiddle * millimeter,
                    "end" : arcEnd * millimeter
                });
        starts = append(starts, arcStart);
        ends = append(ends, arcEnd);
    }

    for (var i = 0; i < count; i += 1)
    {
        const lineStart = ends[i];
        const lineEnd = starts[(i + 1) % count];
        // Two arcs that meet, as on a fully rounded end, need no line between them.
        if (norm(lineEnd - lineStart) > 0.001)
        {
            skLineSegment(sketch, name ~ "Line" ~ i, {
                        "start" : lineStart * millimeter,
                        "end" : lineEnd * millimeter
                    });
        }
    }
}

// Draws a circle at each [x, y] position.
function drawHoles(sketch is Sketch, positions is array, diameter is number)
{
    for (var i = 0; i < size(positions); i += 1)
    {
        skCircle(sketch, "hole" ~ i, {
                    "center" : vector(positions[i][0], positions[i][1]) * millimeter,
                    "radius" : diameter / 2 * millimeter
                });
    }
}

// Extrudes a solved sketch, leaving out holes inside its outline, then deletes the sketch.
function extrudeSketch(context is Context, id is Id, sketchName is string, bodyName is string,
    direction is Vector, depth is number)
{
    opExtrude(context, id + bodyName, {
                "entities" : qSketchRegion(id + sketchName, true),
                "direction" : direction,
                "endBound" : BoundingType.BLIND,
                "endDepth" : depth * millimeter
            });
    opDeleteBodies(context, id + (bodyName ~ "CleanUp"), {
                "entities" : qCreatedBy(id + sketchName, EntityType.BODY)
            });
}

function subtractBodies(context is Context, id is Id, targetId is Id, toolIds is array)
{
    var tools = [];
    for (var toolId in toolIds)
    {
        tools = append(tools, qCreatedBy(toolId, EntityType.BODY));
    }
    opBoolean(context, id, {
                "tools" : qUnion(tools),
                "targets" : qCreatedBy(targetId, EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
}

// Marks the M3 cylinder of the given diameter as threaded. This is display only and adds no geometry.
function addBeamKitThreads(context is Context, id is Id, cSys is CoordSystem, diameter is number,
    startZ is number, depth is number)
{
    var threadCSys = cSys;
    threadCSys.origin = toWorld(cSys, vector(0, 0, startZ) * millimeter);
    const threadData = createCosmeticThreadDataFromEntity(threadCSys,
            (depth * millimeter).value, (M3_PITCH * millimeter).value);

    const cylinders = qGeometry(qCreatedBy(id, EntityType.FACE), GeometryType.CYLINDER);
    for (var face in evaluateQuery(context, cylinders))
    {
        const surface = evSurfaceDefinition(context, { "face" : face });
        if (tolerantEquals(surface.radius, diameter / 2 * millimeter))
        {
            addCosmeticThreadAttribute(context, face, threadData);
        }
    }
}
