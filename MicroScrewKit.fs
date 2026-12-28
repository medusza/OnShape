FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");
import(path : "onshape/std/cosmeticThreadUtils.fs", version : "2960.0");

// M1 / M1.2 / M1.4 / M1.7 Phillips pan head self-tapping screw kit (1000 pieces).
//
// The underside of the head sits on the selected point, with the shank towards -Z.

export enum MicroScrewItem
{
    annotation { "Name" : "Single screw" }
    SINGLE,
    annotation { "Name" : "Entire kit" }
    KIT
}

export enum MicroScrewSize
{
    annotation { "Name" : "M1" }
    M1,
    annotation { "Name" : "M1.2" }
    M1_2,
    annotation { "Name" : "M1.4" }
    M1_4,
    annotation { "Name" : "M1.7" }
    M1_7
}

// Lengths supplied for M1 and M1.2
export enum MicroScrewLengthSmall
{
    annotation { "Name" : "3 mm" }
    L3,
    annotation { "Name" : "4 mm" }
    L4,
    annotation { "Name" : "5 mm" }
    L5
}

// Lengths supplied for M1.4
export enum MicroScrewLengthMedium
{
    annotation { "Name" : "4 mm" }
    L4,
    annotation { "Name" : "5 mm" }
    L5
}

// Lengths supplied for M1.7
export enum MicroScrewLengthLarge
{
    annotation { "Name" : "5 mm" }
    L5,
    annotation { "Name" : "6 mm" }
    L6
}

const MICRO_LENGTHS_SMALL = {
        MicroScrewLengthSmall.L3 : 3,
        MicroScrewLengthSmall.L4 : 4,
        MicroScrewLengthSmall.L5 : 5
    };

const MICRO_LENGTHS_MEDIUM = {
        MicroScrewLengthMedium.L4 : 4,
        MicroScrewLengthMedium.L5 : 5
    };

const MICRO_LENGTHS_LARGE = {
        MicroScrewLengthLarge.L5 : 5,
        MicroScrewLengthLarge.L6 : 6
    };

// Dimensions in millimeters. Only the diameters "d" and the lengths are from the kit label.
// The rest are typical values that vary between makers: adjust them to match a measured screw.
const MICRO_SIZES = {
        MicroScrewSize.M1 : {
            "name" : "M1", "d" : 1, "pitch" : 0.4, "headDiameter" : 1.8, "headHeight" : 0.55,
            "pilot" : 0.8, "kitLengths" : [3, 4, 5]
        },
        MicroScrewSize.M1_2 : {
            "name" : "M1.2", "d" : 1.2, "pitch" : 0.45, "headDiameter" : 2, "headHeight" : 0.6,
            "pilot" : 0.95, "kitLengths" : [3, 4, 5]
        },
        MicroScrewSize.M1_4 : {
            "name" : "M1.4", "d" : 1.4, "pitch" : 0.5, "headDiameter" : 2.4, "headHeight" : 0.8,
            "pilot" : 1.1, "kitLengths" : [4, 5]
        },
        MicroScrewSize.M1_7 : {
            "name" : "M1.7", "d" : 1.7, "pitch" : 0.6, "headDiameter" : 3, "headHeight" : 1,
            "pilot" : 1.35, "kitLengths" : [5, 6]
        }
    };

// Proportions of the head, cross recess and point.
const HEAD_SIDE = 0.35; // straight side, fraction of the head height
const RECESS_SPAN = 0.6; // tip to tip, fraction of the head diameter
const RECESS_WIDTH = 0.15; // width of each arm, fraction of the head diameter
const RECESS_DEPTH = 0.6; // fraction of the head height
const POINT_LENGTH = 1; // length of the point, multiple of the screw diameter

const MICRO_SPACING = 5; // mm between screws when creating the entire kit

// Added to the pilot hole diameter. Use a positive value if printed holes come out too tight.
const PILOT_ADJUSTMENT_BOUNDS = { (millimeter) : [-0.5, 0, 1] } as LengthBoundSpec;
// Extra pilot hole depth below the point of the screw.
const PILOT_EXTRA_DEPTH_BOUNDS = { (millimeter) : [0, 0.5, 100] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Micro screw kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates M1 to M1.7 Phillips pan head self-tapping screws, with optional pilot holes." }
export const microScrewKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.item is MicroScrewItem;

        if (definition.item == MicroScrewItem.SINGLE)
        {
            annotation { "Name" : "Size", "Default" : MicroScrewSize.M1_4, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.size is MicroScrewSize;

            if (definition.size == MicroScrewSize.M1 || definition.size == MicroScrewSize.M1_2)
            {
                annotation { "Name" : "Length", "Default" : MicroScrewLengthSmall.L4 }
                definition.lengthSmall is MicroScrewLengthSmall;
            }
            else if (definition.size == MicroScrewSize.M1_4)
            {
                annotation { "Name" : "Length", "Default" : MicroScrewLengthMedium.L4 }
                definition.lengthMedium is MicroScrewLengthMedium;
            }
            else
            {
                annotation { "Name" : "Length", "Default" : MicroScrewLengthLarge.L5 }
                definition.lengthLarge is MicroScrewLengthLarge;
            }
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Cosmetic threads", "Default" : true }
        definition.cosmeticThreads is boolean;

        annotation { "Name" : "Cut pilot holes", "Default" : false }
        definition.cutHoles is boolean;

        if (definition.cutHoles)
        {
            annotation { "Group Name" : "Pilot holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Parts to cut",
                            "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                definition.holeTargets is Query;

                annotation { "Name" : "Diameter adjustment" }
                isLength(definition.pilotAdjustment, PILOT_ADJUSTMENT_BOUNDS);

                annotation { "Name" : "Extra depth" }
                isLength(definition.pilotExtraDepth, PILOT_EXTRA_DEPTH_BOUNDS);
            }
        }
    }
    {
        if (definition.cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut pilot holes in.", ["holeTargets"]);
        }

        const locations = getMicroScrewLocations(context, definition.locations, definition.flip);
        const screws = getMicroScrewList(definition);
        var holeTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(screws); j += 1)
            {
                const screw = screws[j];
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(screw.x, screw.y, 0) * millimeter);
                const screwId = id + ("location" ~ i) + ("screw" ~ j);
                buildMicroScrew(context, screwId, screw, cSys, definition.cosmeticThreads);

                if (definition.cutHoles)
                {
                    buildPilotTool(context, screwId, screw, cSys, definition.pilotAdjustment, definition.pilotExtraDepth);
                    holeTools = append(holeTools, qCreatedBy(screwId + "pilotTool", EntityType.BODY));
                }
            }
        }

        if (definition.cutHoles)
        {
            cutPilotHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        const itemName = definition.item == MicroScrewItem.KIT ? "M1-M1.7 micro screw kit" : screws[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    });

// Returns the list of screws to build at each location.
function getMicroScrewList(definition is map) returns array
{
    if (definition.item == MicroScrewItem.SINGLE)
    {
        var length;
        if (definition.size == MicroScrewSize.M1_4)
        {
            length = MICRO_LENGTHS_MEDIUM[definition.lengthMedium];
        }
        else if (definition.size == MicroScrewSize.M1_7)
        {
            length = MICRO_LENGTHS_LARGE[definition.lengthLarge];
        }
        else
        {
            length = MICRO_LENGTHS_SMALL[definition.lengthSmall];
        }
        return [makeMicroScrew(MICRO_SIZES[definition.size], length, 0, 0)];
    }

    // One of each screw: a row per diameter, shortest to longest.
    var screws = [];
    const kitSizes = [MicroScrewSize.M1, MicroScrewSize.M1_2, MicroScrewSize.M1_4, MicroScrewSize.M1_7];
    for (var row = 0; row < size(kitSizes); row += 1)
    {
        const dims = MICRO_SIZES[kitSizes[row]];
        for (var k = 0; k < size(dims.kitLengths); k += 1)
        {
            screws = append(screws, makeMicroScrew(dims, dims.kitLengths[k], k * MICRO_SPACING, -row * MICRO_SPACING));
        }
    }
    return screws;
}

function makeMicroScrew(dims is map, length is number, x is number, y is number) returns map
{
    return {
            "dims" : dims, "length" : length, "x" : x, "y" : y,
            "name" : dims.name ~ " x " ~ length ~ " pan head self-tapping screw"
        };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getMicroScrewLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one screw at the world origin, moves it into place and sets its properties.
function buildMicroScrew(context is Context, id is Id, screw is map, cSys is CoordSystem, cosmeticThreads is boolean)
{
    const dims = screw.dims;
    revolveScrewBody(context, id, dims, screw.length);
    cutCrossRecess(context, id, dims);

    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    if (cosmeticThreads)
    {
        addMicroScrewThreads(context, id, cSys, dims, screw.length);
    }

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : screw.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.75, 0.75, 0.77) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Carbon steel", 7.85 * gram / centimeter ^ 3) });
}

// Revolves the pointed shank and domed head as one solid.
function revolveScrewBody(context is Context, id is Id, dims is map, length is number)
{
    const shankRadius = dims.d / 2;
    const headRadius = dims.headDiameter / 2;
    const sideHeight = dims.headHeight * HEAD_SIDE;

    const corners = [
            vector(0, dims.headHeight),
            vector(0, -length),
            vector(shankRadius, dims.d * POINT_LENGTH - length),
            vector(shankRadius, 0),
            vector(headRadius, 0),
            vector(headRadius, sideHeight)
        ];

    // Half profile in the XZ plane: sketch X = world X, sketch Y = world Z.
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(WORLD_ORIGIN, -Y_DIRECTION, X_DIRECTION)
            });
    for (var i = 0; i < size(corners) - 1; i += 1)
    {
        skLineSegment(profile, "line" ~ i, {
                    "start" : corners[i] * millimeter,
                    "end" : corners[i + 1] * millimeter
                });
    }

    // The dome is an arc centered on the screw axis, so it is level at the top of the head.
    const domeHeight = dims.headHeight - sideHeight;
    const domeRadius = (headRadius ^ 2 + domeHeight ^ 2) / (2 * domeHeight);
    const halfAngle = asin(headRadius / domeRadius) / 2;
    skArc(profile, "dome", {
                "start" : corners[5] * millimeter,
                "mid" : vector(domeRadius * sin(halfAngle), dims.headHeight - domeRadius + domeRadius * cos(halfAngle)) * millimeter,
                "end" : corners[0] * millimeter
            });
    skSolve(profile);

    opRevolve(context, id + "body", {
                "entities" : qSketchRegion(id + "profile"),
                "axis" : line(WORLD_ORIGIN, Z_DIRECTION),
                "angleForward" : 360 * degree
            });
    opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "profile", EntityType.BODY) });
}

// Cuts a simplified, straight-sided Phillips cross into the head.
function cutCrossRecess(context is Context, id is Id, dims is map)
{
    const a = dims.headDiameter * RECESS_SPAN / 2;
    const b = dims.headDiameter * RECESS_WIDTH / 2;
    const depth = dims.headHeight * RECESS_DEPTH;

    const recess = newSketchOnPlane(context, id + "recessSketch", {
                "sketchPlane" : plane(vector(0, 0, dims.headHeight - depth) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    skPolyline(recess, "cross", {
                "points" : [
                        vector(a, -b) * millimeter,
                        vector(a, b) * millimeter,
                        vector(b, b) * millimeter,
                        vector(b, a) * millimeter,
                        vector(-b, a) * millimeter,
                        vector(-b, b) * millimeter,
                        vector(-a, b) * millimeter,
                        vector(-a, -b) * millimeter,
                        vector(-b, -b) * millimeter,
                        vector(-b, -a) * millimeter,
                        vector(b, -a) * millimeter,
                        vector(b, -b) * millimeter,
                        vector(a, -b) * millimeter
                    ]
            });
    skSolve(recess);

    // The cutter runs out past the top of the head.
    opExtrude(context, id + "recessTool", {
                "entities" : qSketchRegion(id + "recessSketch"),
                "direction" : Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : (depth + 1) * millimeter
            });
    opBoolean(context, id + "recessCut", {
                "tools" : qCreatedBy(id + "recessTool", EntityType.BODY),
                "targets" : qCreatedBy(id + "body", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
    opDeleteBodies(context, id + "recessCleanUp", { "entities" : qCreatedBy(id + "recessSketch", EntityType.BODY) });
}

// Builds the cylinder that will be subtracted for one pilot hole. It starts level with the underside of the head.
function buildPilotTool(context is Context, id is Id, screw is map, cSys is CoordSystem,
    adjustment is ValueWithUnits, extraDepth is ValueWithUnits)
{
    const pilotSketch = newSketchOnPlane(context, id + "pilotSketch", { "sketchPlane" : plane(cSys) });
    skCircle(pilotSketch, "hole", {
                "center" : vector(0, 0) * millimeter,
                "radius" : (screw.dims.pilot * millimeter + adjustment) / 2
            });
    skSolve(pilotSketch);

    opExtrude(context, id + "pilotTool", {
                "entities" : qSketchRegion(id + "pilotSketch"),
                "direction" : -cSys.zAxis,
                "endBound" : BoundingType.BLIND,
                "endDepth" : screw.length * millimeter + extraDepth
            });
    opDeleteBodies(context, id + "pilotCleanUp", { "entities" : qCreatedBy(id + "pilotSketch", EntityType.BODY) });
}

// Subtracts all the pilot hole cylinders, and warns if they missed the selected parts.
function cutPilotHoles(context is Context, id is Id, tools is Query, targets is Query)
{
    const volumeBefore = evVolume(context, { "entities" : targets });
    opBoolean(context, id + "pilotCut", {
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

// Marks the straight part of the shank as threaded. This is display only and adds no geometry.
function addMicroScrewThreads(context is Context, id is Id, cSys is CoordSystem, dims is map, length is number)
{
    const threadLength = length - dims.d * POINT_LENGTH;
    var threadCSys = cSys;
    threadCSys.origin = toWorld(cSys, vector(0, 0, -threadLength) * millimeter);
    const threadData = createCosmeticThreadDataFromEntity(threadCSys,
            (threadLength * millimeter).value, (dims.pitch * millimeter).value);

    const cylinders = qGeometry(qCreatedBy(id + "body", EntityType.FACE), GeometryType.CYLINDER);
    for (var face in evaluateQuery(context, cylinders))
    {
        const surface = evSurfaceDefinition(context, { "face" : face });
        if (tolerantEquals(surface.radius, dims.d / 2 * millimeter))
        {
            addCosmeticThreadAttribute(context, face, threadData);
        }
    }
}
