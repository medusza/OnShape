FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");
import(path : "onshape/std/cosmeticThreadUtils.fs", version : "2960.0");

// M2 / M3 / M4 socket head cap screw, nut and washer kit (1200 piece assortment).
//
// Every part is built along Z with its bearing face on the origin:
//   screw  - underside of head at Z = 0, shank towards -Z, head towards +Z
//   nut    - Z = 0 to thickness
//   washer - Z = 0 to thickness

export enum KitItem
{
    annotation { "Name" : "Screw" }
    SCREW,
    annotation { "Name" : "Nut" }
    NUT,
    annotation { "Name" : "Washer" }
    WASHER,
    annotation { "Name" : "Entire kit" }
    KIT
}

export enum KitSize
{
    annotation { "Name" : "M2" }
    M2,
    annotation { "Name" : "M3" }
    M3,
    annotation { "Name" : "M4" }
    M4
}

// Lengths supplied for M2
export enum KitLengthM2
{
    annotation { "Name" : "6 mm" }
    L6,
    annotation { "Name" : "8 mm" }
    L8,
    annotation { "Name" : "10 mm" }
    L10,
    annotation { "Name" : "12 mm" }
    L12,
    annotation { "Name" : "16 mm" }
    L16,
    annotation { "Name" : "20 mm" }
    L20
}

// Lengths supplied for M3 and M4
export enum KitLengthM3M4
{
    annotation { "Name" : "6 mm" }
    L6,
    annotation { "Name" : "10 mm" }
    L10,
    annotation { "Name" : "12 mm" }
    L12,
    annotation { "Name" : "16 mm" }
    L16,
    annotation { "Name" : "20 mm" }
    L20,
    annotation { "Name" : "30 mm" }
    L30
}

const LENGTHS_M2 = {
        KitLengthM2.L6 : 6,
        KitLengthM2.L8 : 8,
        KitLengthM2.L10 : 10,
        KitLengthM2.L12 : 12,
        KitLengthM2.L16 : 16,
        KitLengthM2.L20 : 20
    };

const LENGTHS_M3_M4 = {
        KitLengthM3M4.L6 : 6,
        KitLengthM3M4.L10 : 10,
        KitLengthM3M4.L12 : 12,
        KitLengthM3M4.L16 : 16,
        KitLengthM3M4.L20 : 20,
        KitLengthM3M4.L30 : 30
    };

// Nominal dimensions in millimeters.
// Screws: ISO 4762. Nuts: ISO 4032 (maximum thickness). Washers: ISO 7089.
const SIZES = {
        KitSize.M2 : {
            "name" : "M2", "d" : 2, "pitch" : 0.4, "tapDrill" : 1.6,
            "headDiameter" : 3.8, "headHeight" : 2, "hexKey" : 1.5, "socketDepth" : 1,
            "nutWidth" : 4, "nutHeight" : 1.6,
            "washerInner" : 2.2, "washerOuter" : 5, "washerThickness" : 0.3,
            "kitLengths" : [20, 16, 12, 10, 8, 6]
        },
        KitSize.M3 : {
            "name" : "M3", "d" : 3, "pitch" : 0.5, "tapDrill" : 2.5,
            "headDiameter" : 5.5, "headHeight" : 3, "hexKey" : 2.5, "socketDepth" : 1.3,
            "nutWidth" : 5.5, "nutHeight" : 2.4,
            "washerInner" : 3.2, "washerOuter" : 7, "washerThickness" : 0.5,
            "kitLengths" : [30, 20, 16, 12, 10, 6]
        },
        KitSize.M4 : {
            "name" : "M4", "d" : 4, "pitch" : 0.7, "tapDrill" : 3.3,
            "headDiameter" : 7, "headHeight" : 4, "hexKey" : 3, "socketDepth" : 2,
            "nutWidth" : 7, "nutHeight" : 3.2,
            "washerInner" : 4.3, "washerOuter" : 9, "washerThickness" : 0.8,
            "kitLengths" : [30, 20, 16, 12, 10, 6]
        }
    };

const KIT_SPACING = 12; // mm between parts when creating the entire kit

annotation { "Feature Type Name" : "Metric screw kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates M2, M3 and M4 socket head cap screws, nuts and washers." }
export const metricScrewKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item" }
        definition.item is KitItem;

        if (definition.item != KitItem.KIT)
        {
            annotation { "Name" : "Size", "Default" : KitSize.M3, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.size is KitSize;

            if (definition.item == KitItem.SCREW)
            {
                if (definition.size == KitSize.M2)
                {
                    annotation { "Name" : "Length", "Default" : KitLengthM2.L10 }
                    definition.lengthM2 is KitLengthM2;
                }
                else
                {
                    annotation { "Name" : "Length", "Default" : KitLengthM3M4.L10 }
                    definition.lengthM3M4 is KitLengthM3M4;
                }
            }
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Cosmetic threads", "Default" : true }
        definition.cosmeticThreads is boolean;
    }
    {
        const locations = getLocations(context, definition.locations, definition.flip);
        const parts = getPartList(definition);

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(parts); j += 1)
            {
                const part = parts[j];
                const partId = id + ("location" ~ i) + ("part" ~ j);
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(part.x, part.y, 0) * millimeter);
                buildPart(context, partId, part, cSys, definition.cosmeticThreads);
            }
        }

        const itemName = definition.item == KitItem.KIT ? "M2-M4 screw kit" : parts[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    });

// Returns the list of parts to build at each location.
function getPartList(definition is map) returns array
{
    if (definition.item != KitItem.KIT)
    {
        var length = 0;
        if (definition.item == KitItem.SCREW)
        {
            length = definition.size == KitSize.M2 ? LENGTHS_M2[definition.lengthM2] : LENGTHS_M3_M4[definition.lengthM3M4];
        }
        return [makePart(definition.item, SIZES[definition.size], length, 0, 0)];
    }

    // One of each part, in the same order as the box: washer, nut, then longest to shortest screw.
    var parts = [];
    const kitSizes = [KitSize.M2, KitSize.M3, KitSize.M4];
    for (var row = 0; row < size(kitSizes); row += 1)
    {
        const dims = SIZES[kitSizes[row]];
        const y = -row * KIT_SPACING;
        parts = append(parts, makePart(KitItem.WASHER, dims, 0, 0, y));
        parts = append(parts, makePart(KitItem.NUT, dims, 0, KIT_SPACING, y));
        for (var k = 0; k < size(dims.kitLengths); k += 1)
        {
            parts = append(parts, makePart(KitItem.SCREW, dims, dims.kitLengths[k], (k + 2) * KIT_SPACING, y));
        }
    }
    return parts;
}

function makePart(item is KitItem, dims is map, length is number, x is number, y is number) returns map
{
    var name = dims.name ~ " washer";
    if (item == KitItem.SCREW)
    {
        name = dims.name ~ " x " ~ length ~ " socket head cap screw";
    }
    else if (item == KitItem.NUT)
    {
        name = dims.name ~ " hex nut";
    }
    return { "item" : item, "dims" : dims, "length" : length, "x" : x, "y" : y, "name" : name };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getLocations(context is Context, selection is Query, flip is boolean) returns array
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

    if (flip)
    {
        for (var i = 0; i < size(locations); i += 1)
        {
            locations[i] = coordSystem(locations[i].origin, locations[i].xAxis, -locations[i].zAxis);
        }
    }
    return locations;
}

// Builds one part at the world origin, moves it into place and sets its properties.
function buildPart(context is Context, id is Id, part is map, cSys is CoordSystem, cosmeticThreads is boolean)
{
    const dims = part.dims;
    if (part.item == KitItem.SCREW)
    {
        buildScrew(context, id, dims, part.length);
    }
    else if (part.item == KitItem.NUT)
    {
        buildNut(context, id, dims);
    }
    else
    {
        buildWasher(context, id, dims);
    }

    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    if (cosmeticThreads && part.item != KitItem.WASHER)
    {
        const isScrew = part.item == KitItem.SCREW;
        const diameter = isScrew ? dims.d : dims.tapDrill;
        const depth = isScrew ? part.length : dims.nutHeight;
        // Threads start at the screw tip, or at the bottom of the nut, and run along +Z.
        const startZ = isScrew ? -part.length : 0;
        addThreads(context, id, cSys, diameter, startZ, depth, dims.pitch);
    }

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : part.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.12, 0.12, 0.13) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Alloy steel", 7.85 * gram / centimeter ^ 3) });
}

function buildScrew(context is Context, id is Id, dims is map, length is number)
{
    const shankRadius = dims.d / 2;
    const headRadius = dims.headDiameter / 2;
    const tipChamfer = 0.6 * dims.pitch;
    const headChamfer = 0.1 * dims.headHeight;

    // Half profile in the XZ plane: sketch X = world X, sketch Y = world Z.
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(WORLD_ORIGIN, -Y_DIRECTION, X_DIRECTION)
            });
    skPolyline(profile, "outline", {
                "points" : [
                        vector(0, -length) * millimeter,
                        vector(shankRadius - tipChamfer, -length) * millimeter,
                        vector(shankRadius, tipChamfer - length) * millimeter,
                        vector(shankRadius, 0) * millimeter,
                        vector(headRadius, 0) * millimeter,
                        vector(headRadius, dims.headHeight - headChamfer) * millimeter,
                        vector(headRadius - headChamfer, dims.headHeight) * millimeter,
                        vector(0, dims.headHeight) * millimeter,
                        vector(0, -length) * millimeter
                    ]
            });
    skSolve(profile);

    opRevolve(context, id + "body", {
                "entities" : qSketchRegion(id + "profile"),
                "axis" : line(WORLD_ORIGIN, Z_DIRECTION),
                "angleForward" : 360 * degree
            });

    // Hex socket: starts at the socket floor and runs out past the top of the head.
    const socket = newSketchOnPlane(context, id + "socketSketch", {
                "sketchPlane" : plane(vector(0, 0, dims.headHeight - dims.socketDepth) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    skRegularPolygon(socket, "hex", {
                "center" : vector(0, 0) * millimeter,
                "firstVertex" : vector(dims.hexKey / sqrt(3), 0) * millimeter,
                "sides" : 6
            });
    skSolve(socket);

    opExtrude(context, id + "socketTool", {
                "entities" : qSketchRegion(id + "socketSketch"),
                "direction" : Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : (dims.socketDepth + 1) * millimeter
            });
    opBoolean(context, id + "socketCut", {
                "tools" : qCreatedBy(id + "socketTool", EntityType.BODY),
                "targets" : qCreatedBy(id + "body", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });

    opDeleteBodies(context, id + "cleanUp", {
                "entities" : qUnion([
                            qCreatedBy(id + "profile", EntityType.BODY),
                            qCreatedBy(id + "socketSketch", EntityType.BODY)
                        ])
            });
}

function buildNut(context is Context, id is Id, dims is map)
{
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(WORLD_ORIGIN, Z_DIRECTION, X_DIRECTION)
            });
    skRegularPolygon(profile, "hex", {
                "center" : vector(0, 0) * millimeter,
                "firstVertex" : vector(dims.nutWidth / sqrt(3), 0) * millimeter,
                "sides" : 6
            });
    skCircle(profile, "hole", {
                "center" : vector(0, 0) * millimeter,
                "radius" : dims.tapDrill / 2 * millimeter
            });
    skSolve(profile);
    extrudeProfile(context, id, dims.nutHeight);
}

function buildWasher(context is Context, id is Id, dims is map)
{
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(WORLD_ORIGIN, Z_DIRECTION, X_DIRECTION)
            });
    skCircle(profile, "outer", {
                "center" : vector(0, 0) * millimeter,
                "radius" : dims.washerOuter / 2 * millimeter
            });
    skCircle(profile, "hole", {
                "center" : vector(0, 0) * millimeter,
                "radius" : dims.washerInner / 2 * millimeter
            });
    skSolve(profile);
    extrudeProfile(context, id, dims.washerThickness);
}

// Extrudes the ring-shaped region of the "profile" sketch along +Z, then deletes the sketch.
function extrudeProfile(context is Context, id is Id, thickness is number)
{
    opExtrude(context, id + "body", {
                "entities" : qSketchRegion(id + "profile", true),
                "direction" : Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : thickness * millimeter
            });
    opDeleteBodies(context, id + "cleanUp", {
                "entities" : qCreatedBy(id + "profile", EntityType.BODY)
            });
}

// Marks the cylinder of the given diameter as threaded. This is display only and adds no geometry.
function addThreads(context is Context, id is Id, cSys is CoordSystem, diameter is number, startZ is number,
    depth is number, pitch is number)
{
    var threadCSys = cSys;
    threadCSys.origin = toWorld(cSys, vector(0, 0, startZ) * millimeter);
    const threadData = createCosmeticThreadDataFromEntity(threadCSys,
            (depth * millimeter).value, (pitch * millimeter).value);

    const cylinders = qGeometry(qCreatedBy(id + "body", EntityType.FACE), GeometryType.CYLINDER);
    for (var face in evaluateQuery(context, cylinders))
    {
        const surface = evSurfaceDefinition(context, { "face" : face });
        if (tolerantEquals(surface.radius, diameter / 2 * millimeter))
        {
            addCosmeticThreadAttribute(context, face, threadData);
        }
    }
}
