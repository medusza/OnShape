FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");
import(path : "onshape/std/cosmeticThreadUtils.fs", version : "2960.0");

// M2 / M3 / M4 / M5 knurled brass threaded insert kit (460 piece assortment).
// Label sizes read: thread x length x outside diameter.
//
// Every insert has its top face on the selected point and extends towards -Z,
// so a point on the surface of a part gives an insert that sits flush in it.

export enum InsertItem
{
    annotation { "Name" : "Single insert" }
    SINGLE,
    annotation { "Name" : "Entire kit" }
    KIT
}

export enum InsertSize
{
    annotation { "Name" : "M2" }
    M2,
    annotation { "Name" : "M3" }
    M3,
    annotation { "Name" : "M4" }
    M4,
    annotation { "Name" : "M5" }
    M5
}

// Lengths supplied for M2, M3 and M4
export enum InsertLength
{
    annotation { "Name" : "4 mm" }
    L4,
    annotation { "Name" : "6 mm" }
    L6,
    annotation { "Name" : "8 mm" }
    L8,
    annotation { "Name" : "10 mm" }
    L10
}

// Lengths supplied for M5
export enum InsertLengthM5
{
    annotation { "Name" : "6 mm" }
    L6,
    annotation { "Name" : "8 mm" }
    L8,
    annotation { "Name" : "10 mm" }
    L10
}

const INSERT_LENGTHS = {
        InsertLength.L4 : 4,
        InsertLength.L6 : 6,
        InsertLength.L8 : 8,
        InsertLength.L10 : 10
    };

const INSERT_LENGTHS_M5 = {
        InsertLengthM5.L6 : 6,
        InsertLengthM5.L8 : 8,
        InsertLengthM5.L10 : 10
    };

// Dimensions in millimeters. Outside diameters and lengths are from the kit label.
// "twoGroovesFrom" is the shortest length drawn on the label with two grooves instead of one.
const INSERT_SIZES = {
        InsertSize.M2 : {
            "name" : "M2", "pitch" : 0.4, "tapDrill" : 1.6, "outer" : 3.5,
            "teeth" : 18, "twoGroovesFrom" : 8, "kitLengths" : [10, 8, 6, 4]
        },
        InsertSize.M3 : {
            "name" : "M3", "pitch" : 0.5, "tapDrill" : 2.5, "outer" : 5,
            "teeth" : 24, "twoGroovesFrom" : 10, "kitLengths" : [10, 8, 6, 4]
        },
        InsertSize.M4 : {
            "name" : "M4", "pitch" : 0.7, "tapDrill" : 3.3, "outer" : 6,
            "teeth" : 28, "twoGroovesFrom" : 10, "kitLengths" : [10, 8, 6, 4]
        },
        InsertSize.M5 : {
            "name" : "M5", "pitch" : 0.8, "tapDrill" : 4.2, "outer" : 7,
            "teeth" : 32, "twoGroovesFrom" : 10, "kitLengths" : [10, 8, 6]
        }
    };

// Estimated details that are not on the label: adjust these to match a measured insert.
const KNURL_DEPTH = 0.25; // mm, tooth tip to root
const GROOVE_DEPTH = 0.4; // mm, below the outside diameter
const SINGLE_GROOVE_WIDTH = 0.25; // fraction of the length
const DOUBLE_GROOVE_WIDTH = 0.15; // fraction of the length, each groove

const INSERT_SPACING = 12; // mm between inserts when creating the entire kit

// How much smaller than the insert's outside diameter the mounting hole is.
const HOLE_UNDERSIZE_BOUNDS = { (millimeter) : [0, 0.4, 1.5] } as LengthBoundSpec;
// Extra hole depth below the insert, for displaced plastic and the screw tip.
const HOLE_EXTRA_DEPTH_BOUNDS = { (millimeter) : [0, 1, 100] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Threaded insert kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates M2, M3, M4 and M5 knurled brass threaded inserts." }
export const threadedInsertKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.item is InsertItem;

        if (definition.item == InsertItem.SINGLE)
        {
            annotation { "Name" : "Size", "Default" : InsertSize.M3, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.size is InsertSize;

            if (definition.size == InsertSize.M5)
            {
                annotation { "Name" : "Length", "Default" : InsertLengthM5.L6 }
                definition.lengthM5 is InsertLengthM5;
            }
            else
            {
                annotation { "Name" : "Length", "Default" : InsertLength.L6 }
                definition.length is InsertLength;
            }
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        annotation { "Name" : "Knurled", "Default" : true }
        definition.knurled is boolean;

        annotation { "Name" : "Cosmetic threads", "Default" : true }
        definition.cosmeticThreads is boolean;

        annotation { "Name" : "Cut mounting holes", "Default" : false }
        definition.cutHoles is boolean;

        if (definition.cutHoles)
        {
            annotation { "Group Name" : "Mounting holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
            {
                annotation { "Name" : "Parts to cut",
                            "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                definition.holeTargets is Query;

                annotation { "Name" : "Undersize (on diameter)" }
                isLength(definition.holeUndersize, HOLE_UNDERSIZE_BOUNDS);

                annotation { "Name" : "Extra depth" }
                isLength(definition.holeExtraDepth, HOLE_EXTRA_DEPTH_BOUNDS);
            }
        }
    }
    {
        if (definition.cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut mounting holes in.", ["holeTargets"]);
        }

        const locations = getInsertLocations(context, definition.locations, definition.flip);
        const inserts = getInsertList(definition);
        var holeTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(inserts); j += 1)
            {
                const insert = inserts[j];
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(insert.x, insert.y, 0) * millimeter);
                const insertId = id + ("location" ~ i) + ("insert" ~ j);
                buildInsert(context, insertId, insert, cSys, definition.knurled, definition.cosmeticThreads);

                if (definition.cutHoles)
                {
                    buildHoleTool(context, insertId, insert, cSys, definition.holeUndersize, definition.holeExtraDepth);
                    holeTools = append(holeTools, qCreatedBy(insertId + "holeTool", EntityType.BODY));
                }
            }
        }

        if (definition.cutHoles)
        {
            cutMountingHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        const itemName = definition.item == InsertItem.KIT ? "M2-M5 insert kit" : inserts[0].name;
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    });

// Returns the list of inserts to build at each location.
function getInsertList(definition is map) returns array
{
    if (definition.item == InsertItem.SINGLE)
    {
        const length = definition.size == InsertSize.M5 ?
            INSERT_LENGTHS_M5[definition.lengthM5] : INSERT_LENGTHS[definition.length];
        return [makeInsert(INSERT_SIZES[definition.size], length, 0, 0)];
    }

    // One of each insert: a row per thread size, longest to shortest.
    var inserts = [];
    const kitSizes = [InsertSize.M2, InsertSize.M3, InsertSize.M4, InsertSize.M5];
    for (var row = 0; row < size(kitSizes); row += 1)
    {
        const dims = INSERT_SIZES[kitSizes[row]];
        for (var k = 0; k < size(dims.kitLengths); k += 1)
        {
            inserts = append(inserts, makeInsert(dims, dims.kitLengths[k], k * INSERT_SPACING, -row * INSERT_SPACING));
        }
    }
    return inserts;
}

function makeInsert(dims is map, length is number, x is number, y is number) returns map
{
    return {
            "dims" : dims, "length" : length, "x" : x, "y" : y,
            "name" : dims.name ~ " x " ~ length ~ " x " ~ dims.outer ~ " threaded insert"
        };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getInsertLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one insert at the world origin, moves it into place and sets its properties.
function buildInsert(context is Context, id is Id, insert is map, cSys is CoordSystem,
    knurled is boolean, cosmeticThreads is boolean)
{
    const dims = insert.dims;
    const length = insert.length;

    // Cross-section with the threaded bore, extruded over the full length.
    const section = newSketchOnPlane(context, id + "section", {
                "sketchPlane" : plane(vector(0, 0, -length) * millimeter, Z_DIRECTION, X_DIRECTION)
            });
    if (knurled)
    {
        skPolyline(section, "knurl", { "points" : getKnurlPoints(dims) });
    }
    else
    {
        skCircle(section, "outer", {
                    "center" : vector(0, 0) * millimeter,
                    "radius" : dims.outer / 2 * millimeter
                });
    }
    skCircle(section, "bore", {
                "center" : vector(0, 0) * millimeter,
                "radius" : dims.tapDrill / 2 * millimeter
            });
    skSolve(section);

    opExtrude(context, id + "body", {
                "entities" : qSketchRegion(id + "section", true),
                "direction" : Z_DIRECTION,
                "endBound" : BoundingType.BLIND,
                "endDepth" : length * millimeter
            });

    cutGrooves(context, id, dims, length);

    opDeleteBodies(context, id + "cleanUp", {
                "entities" : qUnion([
                            qCreatedBy(id + "section", EntityType.BODY),
                            qCreatedBy(id + "grooveSketch", EntityType.BODY)
                        ])
            });

    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);
    opTransform(context, id + "place", { "bodies" : body, "transform" : toWorld(cSys) });

    if (cosmeticThreads)
    {
        addInsertThreads(context, id, cSys, dims, length);
    }

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : insert.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : color(0.8, 0.62, 0.3) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Brass", 8.5 * gram / centimeter ^ 3) });
}

// Closed zigzag of straight knurl teeth, with the tips on the outside diameter.
function getKnurlPoints(dims is map) returns array
{
    const tipRadius = dims.outer / 2;
    const pointCount = 2 * dims.teeth;
    var points = [];
    for (var i = 0; i < pointCount; i += 1)
    {
        const radius = i % 2 == 0 ? tipRadius : tipRadius - KNURL_DEPTH;
        const angle = i * 360 / pointCount * degree;
        points = append(points, vector(radius * cos(angle), radius * sin(angle)) * millimeter);
    }
    return append(points, points[0]);
}

// Cuts the evenly spaced smooth grooves between the knurled bands.
function cutGrooves(context is Context, id is Id, dims is map, length is number)
{
    const grooveCount = length >= dims.twoGroovesFrom ? 2 : 1;
    const grooveWidth = length * (grooveCount == 2 ? DOUBLE_GROOVE_WIDTH : SINGLE_GROOVE_WIDTH);
    const bandWidth = (length - grooveCount * grooveWidth) / (grooveCount + 1);

    // Half profile in the XZ plane: sketch X = world X, sketch Y = world Z.
    const grooveSketch = newSketchOnPlane(context, id + "grooveSketch", {
                "sketchPlane" : plane(WORLD_ORIGIN, -Y_DIRECTION, X_DIRECTION)
            });
    for (var i = 0; i < grooveCount; i += 1)
    {
        const bottom = -length + bandWidth + i * (bandWidth + grooveWidth);
        skRectangle(grooveSketch, "groove" ~ i, {
                    "firstCorner" : vector(dims.outer / 2 - GROOVE_DEPTH, bottom) * millimeter,
                    "secondCorner" : vector(dims.outer / 2 + 1, bottom + grooveWidth) * millimeter
                });
    }
    skSolve(grooveSketch);

    opRevolve(context, id + "grooveTool", {
                "entities" : qSketchRegion(id + "grooveSketch"),
                "axis" : line(WORLD_ORIGIN, Z_DIRECTION),
                "angleForward" : 360 * degree
            });
    opBoolean(context, id + "grooveCut", {
                "tools" : qCreatedBy(id + "grooveTool", EntityType.BODY),
                "targets" : qCreatedBy(id + "body", EntityType.BODY),
                "operationType" : BooleanOperationType.SUBTRACTION
            });
}

// Builds the cylinder that will be subtracted for one mounting hole. It starts level with the top of the insert.
function buildHoleTool(context is Context, id is Id, insert is map, cSys is CoordSystem,
    undersize is ValueWithUnits, extraDepth is ValueWithUnits)
{
    const holeSketch = newSketchOnPlane(context, id + "holeSketch", { "sketchPlane" : plane(cSys) });
    skCircle(holeSketch, "hole", {
                "center" : vector(0, 0) * millimeter,
                "radius" : (insert.dims.outer * millimeter - undersize) / 2
            });
    skSolve(holeSketch);

    opExtrude(context, id + "holeTool", {
                "entities" : qSketchRegion(id + "holeSketch"),
                "direction" : -cSys.zAxis,
                "endBound" : BoundingType.BLIND,
                "endDepth" : insert.length * millimeter + extraDepth
            });
    opDeleteBodies(context, id + "holeCleanUp", {
                "entities" : qCreatedBy(id + "holeSketch", EntityType.BODY)
            });
}

// Subtracts all the hole cylinders, and warns if they missed the selected parts.
function cutMountingHoles(context is Context, id is Id, tools is Query, targets is Query)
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

// Marks the bore as threaded. This is display only and adds no geometry.
function addInsertThreads(context is Context, id is Id, cSys is CoordSystem, dims is map, length is number)
{
    var threadCSys = cSys;
    threadCSys.origin = toWorld(cSys, vector(0, 0, -length) * millimeter);
    const threadData = createCosmeticThreadDataFromEntity(threadCSys,
            (length * millimeter).value, (dims.pitch * millimeter).value);

    const cylinders = qGeometry(qCreatedBy(id + "body", EntityType.FACE), GeometryType.CYLINDER);
    for (var face in evaluateQuery(context, cylinders))
    {
        const surface = evSurfaceDefinition(context, { "face" : face });
        if (tolerantEquals(surface.radius, dims.tapDrill / 2 * millimeter))
        {
            addCosmeticThreadAttribute(context, face, threadData);
        }
    }
}
