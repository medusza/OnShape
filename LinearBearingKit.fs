FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Printable linear bearings (plain bushings with internal teeth) for 3 to 25 mm smooth rods.
//
// Outside sizes match the common metric linear ball bearings, so they fit the same holders.
// One end face sits on the selected point, with the bearing running towards -Z.

export enum LinearBearingItem
{
    annotation { "Name" : "Single bearing" }
    SINGLE,
    annotation { "Name" : "Full set" }
    SET
}

export enum LinearBearingRod
{
    annotation { "Name" : "3 mm rod" }
    D3,
    annotation { "Name" : "4 mm rod" }
    D4,
    annotation { "Name" : "5 mm rod" }
    D5,
    annotation { "Name" : "6 mm rod" }
    D6,
    annotation { "Name" : "8 mm rod" }
    D8,
    annotation { "Name" : "10 mm rod" }
    D10,
    annotation { "Name" : "12 mm rod" }
    D12,
    annotation { "Name" : "16 mm rod" }
    D16,
    annotation { "Name" : "20 mm rod" }
    D20,
    annotation { "Name" : "25 mm rod" }
    D25
}

// Common lengths. 3 mm bearings have no widely used long version.
export enum LinearBearingLength
{
    annotation { "Name" : "Standard" }
    STANDARD,
    annotation { "Name" : "Long" }
    LONG
}

// 8 mm bearings also come in a short version
export enum LinearBearingLength8
{
    annotation { "Name" : "Short (17 mm)" }
    SHORT,
    annotation { "Name" : "Standard (24 mm)" }
    STANDARD,
    annotation { "Name" : "Long (45 mm)" }
    LONG
}

// Dimensions in millimeters. "teeth" is chosen so each tooth is about 1 mm wide or more at its tip.
const BEARING_SIZES = {
        LinearBearingRod.D3 : { "rod" : 3, "outer" : 7, "standard" : 10, "teeth" : 6 },
        LinearBearingRod.D4 : { "rod" : 4, "outer" : 8, "standard" : 12, "long" : 23, "teeth" : 6 },
        LinearBearingRod.D5 : { "rod" : 5, "outer" : 10, "standard" : 15, "long" : 29, "teeth" : 8 },
        LinearBearingRod.D6 : { "rod" : 6, "outer" : 12, "standard" : 19, "long" : 35, "teeth" : 8 },
        LinearBearingRod.D8 : { "rod" : 8, "outer" : 15, "short" : 17, "standard" : 24, "long" : 45, "teeth" : 12 },
        LinearBearingRod.D10 : { "rod" : 10, "outer" : 19, "standard" : 29, "long" : 55, "teeth" : 12 },
        LinearBearingRod.D12 : { "rod" : 12, "outer" : 21, "standard" : 30, "long" : 57, "teeth" : 14 },
        LinearBearingRod.D16 : { "rod" : 16, "outer" : 28, "standard" : 37, "long" : 70, "teeth" : 18 },
        LinearBearingRod.D20 : { "rod" : 20, "outer" : 32, "standard" : 42, "long" : 80, "teeth" : 20 },
        LinearBearingRod.D25 : { "rod" : 25, "outer" : 40, "standard" : 59, "long" : 112, "teeth" : 24 }
    };

// Proportions of the teeth and edges.
const SLOT_WIDTH = 0.45; // fraction of the tooth spacing at the bore
const SLOT_DEPTH = 0.5; // fraction of the wall thickness
const OUTER_CHAMFER = 0.2; // fraction of the wall thickness
const BORE_CHAMFER = 0.1; // fraction of the wall thickness, helps the rod enter

const BEARING_GAP = 5; // mm between bearings in the full set
const BEARING_ROW_SPACING = 50; // mm between rows in the full set

// Height of the bearing along the rod when "Custom height" is on.
const BEARING_HEIGHT_BOUNDS = { (millimeter) : [5, 24, 500] } as LengthBoundSpec;
// Added to the rod diameter. The best value depends on the printer: print a test piece first.
const ROD_CLEARANCE_BOUNDS = { (millimeter) : [-0.5, 0.2, 1] } as LengthBoundSpec;
// Added to the outside diameter of the bearing.
const OUTER_OFFSET_BOUNDS = { (millimeter) : [-1, 0, 1] } as LengthBoundSpec;
// Added to the nominal outside diameter to size the hole that holds the bearing.
const BEARING_HOLE_CLEARANCE_BOUNDS = { (millimeter) : [-1, 0.2, 5] } as LengthBoundSpec;
// Extra hole depth past the end of the bearing.
const BEARING_HOLE_EXTRA_DEPTH_BOUNDS = { (millimeter) : [0, 0, 500] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Linear bearing kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates printable toothed linear bearings for 3 to 25 mm rods, with optional mounting holes." }
export const linearBearingKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.item is LinearBearingItem;

        if (definition.item == LinearBearingItem.SINGLE)
        {
            annotation { "Name" : "Rod size", "Default" : LinearBearingRod.D8 }
            definition.rod is LinearBearingRod;

            annotation { "Name" : "Custom height", "Default" : false }
            definition.customHeight is boolean;

            if (definition.customHeight)
            {
                annotation { "Name" : "Height" }
                isLength(definition.height, BEARING_HEIGHT_BOUNDS);
            }
            else if (definition.rod == LinearBearingRod.D8)
            {
                annotation { "Name" : "Length", "Default" : LinearBearingLength8.STANDARD }
                definition.length8 is LinearBearingLength8;
            }
            else if (definition.rod != LinearBearingRod.D3)
            {
                annotation { "Name" : "Length", "Default" : LinearBearingLength.STANDARD, "UIHint" : UIHint.HORIZONTAL_ENUM }
                definition.length is LinearBearingLength;
            }
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Rod clearance" }
        isLength(definition.rodClearance, ROD_CLEARANCE_BOUNDS);

        annotation { "Name" : "Outside diameter offset" }
        isLength(definition.outerOffset, OUTER_OFFSET_BOUNDS);

        annotation { "Name" : "Cut mounting holes", "Default" : false }
        definition.cutHoles is boolean;

        if (definition.cutHoles)
        {
            annotation { "Group Name" : "Mounting holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Parts to cut",
                            "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                definition.holeTargets is Query;

                annotation { "Name" : "Hole clearance" }
                isLength(definition.holeClearance, BEARING_HOLE_CLEARANCE_BOUNDS);

                annotation { "Name" : "Extra depth" }
                isLength(definition.holeExtraDepth, BEARING_HOLE_EXTRA_DEPTH_BOUNDS);
            }
        }
    }
    {
        if (definition.cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut mounting holes in.", ["holeTargets"]);
        }

        const locations = getBearingLocations(context, definition.locations, definition.flip);
        const bearings = getBearingList(definition);
        var holeTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(bearings); j += 1)
            {
                const bearing = bearings[j];
                const bearingId = id + ("location" ~ i) + ("bearing" ~ j);
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(bearing.x, bearing.y, 0) * millimeter);
                buildBearing(context, bearingId, bearing, cSys, definition.rodClearance, definition.outerOffset);

                if (definition.cutHoles)
                {
                    buildBearingHoleTool(context, bearingId, cSys,
                        bearing.dims.outer * millimeter + definition.holeClearance,
                        bearing.length * millimeter + definition.holeExtraDepth);
                    holeTools = append(holeTools, qCreatedBy(bearingId + "holeTool", EntityType.BODY));
                }
            }
        }

        if (definition.cutHoles)
        {
            cutBearingHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        const itemName = definition.item == LinearBearingItem.SET ? "Linear bearing set" : bearings[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    }, { "cutHoles" : false, "customHeight" : false });

// Returns the list of bearings to build at each location.
function getBearingList(definition is map) returns array
{
    if (definition.item == LinearBearingItem.SINGLE)
    {
        const dims = BEARING_SIZES[definition.rod];
        var length = dims.standard;
        if (definition.customHeight)
        {
            length = roundToPrecision(definition.height / millimeter, 3);
        }
        else if (definition.rod == LinearBearingRod.D8)
        {
            if (definition.length8 == LinearBearingLength8.SHORT)
            {
                length = dims.short;
            }
            else if (definition.length8 == LinearBearingLength8.LONG)
            {
                length = dims.long;
            }
        }
        else if (definition.rod != LinearBearingRod.D3 && definition.length == LinearBearingLength.LONG)
        {
            length = dims.long;
        }
        return [makeBearing(dims, length, 0, 0)];
    }

    // A column per rod size, with rows for the standard, long and short lengths.
    var bearings = [];
    const rods = [LinearBearingRod.D3, LinearBearingRod.D4, LinearBearingRod.D5, LinearBearingRod.D6, LinearBearingRod.D8,
            LinearBearingRod.D10, LinearBearingRod.D12, LinearBearingRod.D16, LinearBearingRod.D20, LinearBearingRod.D25];
    var x = 0;
    for (var i = 0; i < size(rods); i += 1)
    {
        const dims = BEARING_SIZES[rods[i]];
        if (i > 0)
        {
            x += (BEARING_SIZES[rods[i - 1]].outer + dims.outer) / 2 + BEARING_GAP;
        }
        const lengths = [dims.standard, dims.long, dims.short];
        for (var row = 0; row < size(lengths); row += 1)
        {
            if (lengths[row] != undefined)
            {
                bearings = append(bearings, makeBearing(dims, lengths[row], x, -row * BEARING_ROW_SPACING));
            }
        }
    }
    return bearings;
}

function makeBearing(dims is map, length is number, x is number, y is number) returns map
{
    return {
            "dims" : dims, "length" : length, "x" : x, "y" : y,
            "name" : "Linear bearing " ~ dims.rod ~ " x " ~ dims.outer ~ " x " ~ length
        };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getBearingLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one bearing at the world origin, moves it into place and sets its properties.
function buildBearing(context is Context, id is Id, bearing is map, cSys is CoordSystem,
    rodClearance is ValueWithUnits, outerOffset is ValueWithUnits)
{
    const boreRadius = (bearing.dims.rod * millimeter + rodClearance) / 2;
    const outerRadius = (bearing.dims.outer * millimeter + outerOffset) / 2;
    const length = bearing.length * millimeter;

    revolveBearingBody(context, id, boreRadius, outerRadius, length);
    cutBearingSlots(context, id, boreRadius, outerRadius, length, bearing.dims.teeth);

    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : bearing.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.45, 0.38, 0.27) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("PETG", 1.27 * gram / centimeter ^ 3) });
}

// Revolves a plain tube with chamfered edges.
function revolveBearingBody(context is Context, id is Id, boreRadius is ValueWithUnits, outerRadius is ValueWithUnits,
    length is ValueWithUnits)
{
    const zero = 0 * millimeter;
    const outerChamfer = (outerRadius - boreRadius) * OUTER_CHAMFER;
    const boreChamfer = (outerRadius - boreRadius) * BORE_CHAMFER;

    // Half profile in the XZ plane: sketch X = world X, sketch Y = world Z.
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(WORLD_ORIGIN, -Y_DIRECTION, X_DIRECTION)
            });
    skPolyline(profile, "outline", {
                "points" : [
                        vector(boreRadius + boreChamfer, zero),
                        vector(outerRadius - outerChamfer, zero),
                        vector(outerRadius, -outerChamfer),
                        vector(outerRadius, outerChamfer - length),
                        vector(outerRadius - outerChamfer, -length),
                        vector(boreRadius + boreChamfer, -length),
                        vector(boreRadius, boreChamfer - length),
                        vector(boreRadius, -boreChamfer),
                        vector(boreRadius + boreChamfer, zero)
                    ]
            });
    skSolve(profile);

    opRevolve(context, id + "body", {
                "entities" : qSketchRegion(id + "profile"),
                "axis" : line(WORLD_ORIGIN, Z_DIRECTION),
                "angleForward" : 360 * degree
            });
    opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "profile", EntityType.BODY) });
}

// Cuts straight slots along the full length of the bore, leaving the teeth between them.
function cutBearingSlots(context is Context, id is Id, boreRadius is ValueWithUnits, outerRadius is ValueWithUnits,
    length is ValueWithUnits, teeth is number)
{
    const innerX = boreRadius * 0.7; // inside the bore, and far enough out that the slots do not overlap
    const outerX = boreRadius + (outerRadius - boreRadius) * SLOT_DEPTH;
    const halfWidth = PI * boreRadius / teeth * SLOT_WIDTH;

    // The cutters run 1 mm past both ends of the bearing.
    const slots = newSketchOnPlane(context, id + "slotSketch", {
                "sketchPlane" : plane(vector(0, 0, 1) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    for (var i = 0; i < teeth; i += 1)
    {
        const angle = i * 360 * degree / teeth;
        const along = vector(cos(angle), sin(angle));
        const across = vector(-sin(angle), cos(angle));
        skPolyline(slots, "slot" ~ i, {
                    "points" : [
                            along * innerX - across * halfWidth,
                            along * outerX - across * halfWidth,
                            along * outerX + across * halfWidth,
                            along * innerX + across * halfWidth,
                            along * innerX - across * halfWidth
                        ]
                });
    }
    skSolve(slots);

    opExtrude(context, id + "slotTool", {
                "entities" : qSketchRegion(id + "slotSketch"),
                "direction" : -Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : length + 2 * millimeter
            });
    opBoolean(context, id + "slotCut", {
                "tools" : qCreatedBy(id + "slotTool", EntityType.BODY),
                "targets" : qCreatedBy(id + "body", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    opDeleteBodies(context, id + "slotCleanUp", { "entities" : qCreatedBy(id + "slotSketch", EntityType.BODY) });
}

// Builds the cylinder that will be subtracted for one mounting hole.
function buildBearingHoleTool(context is Context, id is Id, cSys is CoordSystem, diameter is ValueWithUnits, depth is ValueWithUnits)
{
    const holeSketch = newSketchOnPlane(context, id + "holeSketch", { "sketchPlane" : plane(cSys) });
    skCircle(holeSketch, "hole", {
                "center" : vector(0, 0) * millimeter,
                "radius" : diameter / 2
            });
    skSolve(holeSketch);

    opExtrude(context, id + "holeTool", {
                "entities" : qSketchRegion(id + "holeSketch"),
                "direction" : -cSys.zAxis,
                "endBound" : BoundingType.BLIND,
                "endDepth" : depth
            });
    opDeleteBodies(context, id + "holeCleanUp", { "entities" : qCreatedBy(id + "holeSketch", EntityType.BODY) });
}

// Subtracts all the mounting hole cylinders, and warns if they missed the selected parts.
function cutBearingHoles(context is Context, id is Id, tools is Query, targets is Query)
{
    const volumeBefore = evVolume(context, { "entities" : targets });
    opBoolean(context, id + "holeCut", {
                "tools" : tools,
                "targets" : targets,
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    const volumeAfter = evVolume(context, { "entities" : targets });
    if (volumeBefore - volumeAfter < 0.01 * millimeter ^ 3)
    {
        reportFeatureWarning(context, id, "No material was removed. Try flipping the direction or check the selected parts.");
    }
}
