FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Insulated wires: straight, between points, or along a drawn path. Several wires can run side by side.
//
// "Between points" makes a smooth curve through the selected points, in the order they are selected.
// When the first or last one is a mate connector, the wire leaves it along its Z axis.

export enum WireRoute
{
    annotation { "Name" : "Straight" }
    STRAIGHT,
    annotation { "Name" : "Between points" }
    POINTS,
    annotation { "Name" : "Along path" }
    PATH
}

export enum WireGauge
{
    annotation { "Name" : "30 AWG" }
    AWG30,
    annotation { "Name" : "28 AWG" }
    AWG28,
    annotation { "Name" : "26 AWG" }
    AWG26,
    annotation { "Name" : "24 AWG" }
    AWG24,
    annotation { "Name" : "22 AWG" }
    AWG22,
    annotation { "Name" : "20 AWG" }
    AWG20,
    annotation { "Name" : "18 AWG" }
    AWG18,
    annotation { "Name" : "16 AWG" }
    AWG16,
    annotation { "Name" : "Custom" }
    CUSTOM
}

export enum WireColorMode
{
    annotation { "Name" : "Red and black" }
    POWER,
    annotation { "Name" : "Rainbow" }
    RAINBOW,
    annotation { "Name" : "One color" }
    SINGLE
}

export enum WireColor
{
    annotation { "Name" : "Black" }
    BLACK,
    annotation { "Name" : "Brown" }
    BROWN,
    annotation { "Name" : "Red" }
    RED,
    annotation { "Name" : "Orange" }
    ORANGE,
    annotation { "Name" : "Yellow" }
    YELLOW,
    annotation { "Name" : "Green" }
    GREEN,
    annotation { "Name" : "Blue" }
    BLUE,
    annotation { "Name" : "Purple" }
    PURPLE,
    annotation { "Name" : "Gray" }
    GRAY,
    annotation { "Name" : "White" }
    WHITE
}

// Typical stranded hookup wire, in millimeters. The insulation varies between brands.
const WIRE_SIZES = {
        WireGauge.AWG30 : { "name" : "30 AWG", "core" : 0.3, "outer" : 1.1 },
        WireGauge.AWG28 : { "name" : "28 AWG", "core" : 0.38, "outer" : 1.2 },
        WireGauge.AWG26 : { "name" : "26 AWG", "core" : 0.48, "outer" : 1.3 },
        WireGauge.AWG24 : { "name" : "24 AWG", "core" : 0.61, "outer" : 1.4 },
        WireGauge.AWG22 : { "name" : "22 AWG", "core" : 0.76, "outer" : 1.6 },
        WireGauge.AWG20 : { "name" : "20 AWG", "core" : 0.95, "outer" : 1.8 },
        WireGauge.AWG18 : { "name" : "18 AWG", "core" : 1.2, "outer" : 2.1 },
        WireGauge.AWG16 : { "name" : "16 AWG", "core" : 1.5, "outer" : 2.4 }
    };

const WIRE_COLORS = {
        WireColor.BLACK : { "name" : "Black", "value" : color(0.1, 0.1, 0.1) },
        WireColor.BROWN : { "name" : "Brown", "value" : color(0.4, 0.22, 0.1) },
        WireColor.RED : { "name" : "Red", "value" : color(0.85, 0.08, 0.1) },
        WireColor.ORANGE : { "name" : "Orange", "value" : color(0.95, 0.45, 0.05) },
        WireColor.YELLOW : { "name" : "Yellow", "value" : color(0.97, 0.85, 0.1) },
        WireColor.GREEN : { "name" : "Green", "value" : color(0.1, 0.6, 0.2) },
        WireColor.BLUE : { "name" : "Blue", "value" : color(0.1, 0.3, 0.8) },
        WireColor.PURPLE : { "name" : "Purple", "value" : color(0.5, 0.2, 0.65) },
        WireColor.GRAY : { "name" : "Gray", "value" : color(0.55, 0.55, 0.55) },
        WireColor.WHITE : { "name" : "White", "value" : color(0.95, 0.95, 0.95) }
    };

const POWER_ORDER = [WireColor.RED, WireColor.BLACK];
const RAINBOW_ORDER = [WireColor.BROWN, WireColor.RED, WireColor.ORANGE, WireColor.YELLOW, WireColor.GREEN,
        WireColor.BLUE, WireColor.PURPLE, WireColor.GRAY, WireColor.WHITE, WireColor.BLACK];

const COPPER_COLOR = color(0.85, 0.5, 0.3);
const COPPER_DENSITY = 8.96; // g/cm^3
const INSULATION_DENSITY = 1.35; // g/cm^3
const CORE_OVERLAP = 0.05; // mm that a bare end starts inside the wire, so both join into one solid

const WIRE_LENGTH_BOUNDS = { (millimeter) : [1, 100, 5000] } as LengthBoundSpec;
const WIRE_COUNT_BOUNDS = { (unitless) : [1, 2, 40] } as IntegerBoundSpec;
// Distance between wire centers. 2.54 mm matches Dupont connectors.
const WIRE_SPACING_BOUNDS = { (millimeter) : [0.3, 2.54, 50] } as LengthBoundSpec;
const WIRE_ROW_ANGLE_BOUNDS = { (degree) : [-360, 0, 360] } as AngleBoundSpec;
const WIRE_OUTER_BOUNDS = { (millimeter) : [0.3, 1.5, 20] } as LengthBoundSpec;
const WIRE_CORE_BOUNDS = { (millimeter) : [0.1, 0.6, 19] } as LengthBoundSpec;
const WIRE_BARE_BOUNDS = { (millimeter) : [0.5, 3, 50] } as LengthBoundSpec;
// How far the wire runs straight out of a mate connector before it turns. Higher values give wider bends.
const WIRE_BEND_BOUNDS = { (unitless) : [0.1, 1, 5] } as RealBoundSpec;

annotation { "Feature Type Name" : "Wire kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates one or more insulated wires: straight, between points or along a path." }
export const wireKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Route", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.route is WireRoute;

        if (definition.route == WireRoute.STRAIGHT)
        {
            annotation { "Name" : "Length" }
            isLength(definition.length, WIRE_LENGTH_BOUNDS);

            annotation { "Name" : "Locations (origin if empty)",
                        "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
            definition.locations is Query;

            annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
            definition.flip is boolean;
        }
        else if (definition.route == WireRoute.POINTS)
        {
            annotation { "Name" : "Points in order", "Filter" : EntityType.VERTEX || BodyType.MATE_CONNECTOR }
            definition.points is Query;

            annotation { "Name" : "Flip start direction", "Default" : false }
            definition.flipStart is boolean;

            annotation { "Name" : "Flip end direction", "Default" : false }
            definition.flipEnd is boolean;

            annotation { "Name" : "Bend size" }
            isReal(definition.bend, WIRE_BEND_BOUNDS);
        }
        else
        {
            annotation { "Name" : "Path (sketch lines, curves or edges)", "Filter" : EntityType.EDGE }
            definition.path is Query;
        }

        annotation { "Name" : "Wire size", "Default" : WireGauge.AWG26 }
        definition.gauge is WireGauge;

        if (definition.gauge == WireGauge.CUSTOM)
        {
            annotation { "Name" : "Outside diameter" }
            isLength(definition.outerDiameter, WIRE_OUTER_BOUNDS);

            annotation { "Name" : "Copper diameter" }
            isLength(definition.coreDiameter, WIRE_CORE_BOUNDS);
        }

        annotation { "Name" : "Number of wires" }
        isInteger(definition.count, WIRE_COUNT_BOUNDS);

        // Always shown: feature dialogs may not support hiding inputs based on a number.
        annotation { "Name" : "Spacing between centers" }
        isLength(definition.spacing, WIRE_SPACING_BOUNDS);

        annotation { "Name" : "Rotate row" }
        isAngle(definition.rowAngle, WIRE_ROW_ANGLE_BOUNDS);

        annotation { "Name" : "Colors", "Default" : WireColorMode.POWER }
        definition.colorMode is WireColorMode;

        if (definition.colorMode == WireColorMode.SINGLE)
        {
            annotation { "Name" : "Color", "Default" : WireColor.RED }
            definition.singleColor is WireColor;
        }

        annotation { "Name" : "Bare copper ends", "Default" : false }
        definition.bareEnds is boolean;

        if (definition.bareEnds)
        {
            annotation { "Name" : "Bare length" }
            isLength(definition.bareLength, WIRE_BARE_BOUNDS);
        }
    }
    {
        const wireSize = getWireSize(definition);
        if (definition.count > 1 && definition.spacing < wireSize.outer - 0.001 * millimeter)
        {
            throw regenError("The wires overlap. Increase the spacing to at least the outside diameter.", ["spacing"]);
        }

        // Each run is a row of wires that shares one route.
        var runs = [];
        if (definition.route == WireRoute.STRAIGHT)
        {
            for (var location in getWireLocations(context, definition.locations, definition.flip))
            {
                runs = append(runs, { "frame" : location, "length" : definition.length });
            }
        }
        else if (definition.route == WireRoute.POINTS)
        {
            runs = [makePointsRun(context, id + "route", definition)];
        }
        else
        {
            runs = [makePathRun(context, definition.path)];
        }

        for (var i = 0; i < size(runs); i += 1)
        {
            buildWireRun(context, id + ("run" ~ i), runs[i], definition, wireSize);
        }

        if (definition.route == WireRoute.POINTS)
        {
            opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "route", EntityType.BODY) });
        }

        // The name shows the length to cut, including the bare ends.
        var cutLength = runs[0].length;
        if (definition.bareEnds)
        {
            cutLength += 2 * definition.bareLength;
        }
        const itemName = (definition.count > 1 ? definition.count ~ " wires " : "Wire ") ~ wireSize.name ~
            ", " ~ roundToPrecision(cutLength / millimeter, 1) ~ " mm";
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    }, { "flip" : false, "flipStart" : false, "flipEnd" : false, "bareEnds" : false });

function getWireSize(definition is map) returns map
{
    if (definition.gauge != WireGauge.CUSTOM)
    {
        const dims = WIRE_SIZES[definition.gauge];
        return { "name" : dims.name, "core" : dims.core * millimeter, "outer" : dims.outer * millimeter };
    }
    if (definition.coreDiameter >= definition.outerDiameter)
    {
        throw regenError("The copper must be thinner than the outside diameter.", ["coreDiameter"]);
    }
    return {
            "name" : roundToPrecision(definition.outerDiameter / millimeter, 2) ~ " mm",
            "core" : definition.coreDiameter,
            "outer" : definition.outerDiameter
        };
}

function getWireColor(definition is map, index is number) returns map
{
    if (definition.colorMode == WireColorMode.SINGLE)
    {
        return WIRE_COLORS[definition.singleColor];
    }
    const order = definition.colorMode == WireColorMode.RAINBOW ? RAINBOW_ORDER : POWER_ORDER;
    return WIRE_COLORS[order[index % size(order)]];
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getWireLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Creates a smooth curve through the selected points, and returns it as a run.
function makePointsRun(context is Context, id is Id, definition is map) returns map
{
    const entities = evaluateQuery(context, definition.points);
    const last = size(entities) - 1;
    if (last < 1)
    {
        throw regenError("Select at least two points for the wire.", ["points"]);
    }

    var points = [];
    var connectors = []; // undefined for plain points
    var totalDistance = 0 * millimeter;
    for (var i = 0; i <= last; i += 1)
    {
        var connector = undefined;
        if (isQueryEmpty(context, qBodyType(entities[i], BodyType.MATE_CONNECTOR)))
        {
            points = append(points, evVertexPoint(context, { "vertex" : entities[i] }));
        }
        else
        {
            connector = evMateConnector(context, { "mateConnector" : entities[i] });
            points = append(points, connector.origin);
        }
        connectors = append(connectors, connector);

        if (i > 0)
        {
            const distance = norm(points[i] - points[i - 1]);
            if (distance < 0.01 * millimeter)
            {
                throw regenError("Two of the wire points are in the same place.", ["points"]);
            }
            totalDistance += distance;
        }
    }

    var spline = { "points" : points };
    var rowHint = undefined;
    if (connectors[0] != undefined)
    {
        const direction = definition.flipStart ? -connectors[0].zAxis : connectors[0].zAxis;
        spline.startDerivative = direction * totalDistance * definition.bend;
        rowHint = connectors[0].xAxis;
    }
    if (connectors[last] != undefined)
    {
        // The wire arrives against the direction that it would leave the connector.
        const direction = definition.flipEnd ? connectors[last].zAxis : -connectors[last].zAxis;
        spline.endDerivative = direction * totalDistance * definition.bend;
    }

    opFitSpline(context, id, spline);
    return makeCurveRun(context, qCreatedBy(id, EntityType.EDGE), rowHint);
}

// Returns the selected edges as a run.
function makePathRun(context is Context, edges is Query) returns map
{
    const selected = evaluateQuery(context, edges);
    if (size(selected) == 0)
    {
        throw regenError("Select the path for the wire.", ["path"]);
    }

    // Wires from a sketch path lie side by side in the sketch plane.
    var rowHint = undefined;
    const sketchPlane = try silent(evOwnerSketchPlane(context, { "entity" : selected[0] }));
    if (sketchPlane != undefined)
    {
        const start = evEdgeTangentLine(context, { "edge" : selected[0], "parameter" : 0 });
        rowHint = cross(sketchPlane.normal, start.direction);
    }
    return makeCurveRun(context, edges, rowHint);
}

// Measures a connected set of edges. "rowHint" is the preferred direction for a row of wires.
function makeCurveRun(context is Context, edges is Query, rowHint) returns map
{
    var path;
    try
    {
        path = constructPath(context, edges);
    }
    catch
    {
        throw regenError("The path must be one connected line without branches.", ["path"]);
    }
    if (path.closed)
    {
        throw regenError("The path must be open, with a start and an end.", ["path"]);
    }

    const start = evPathTangentLines(context, path, [0]).tangentLines[0];
    var xAxis = perpendicularVector(start.direction);
    if (rowHint != undefined)
    {
        const flat = rowHint - start.direction * dot(rowHint, start.direction);
        if (norm(flat) > 0.01)
        {
            xAxis = normalize(flat);
        }
    }
    return {
            "frame" : coordSystem(start.origin, xAxis, start.direction),
            "path" : edges,
            "length" : evPathLength(context, path)
        };
}

// Builds a row of wires centered on the route.
function buildWireRun(context is Context, id is Id, run is map, definition is map, wireSize is map)
{
    var rowDirection = run.frame.xAxis;
    if (definition.count > 1)
    {
        rowDirection = rotationMatrix3d(run.frame.zAxis, definition.rowAngle) * rowDirection;
    }

    for (var i = 0; i < definition.count; i += 1)
    {
        var center = run.frame.origin;
        if (definition.count > 1)
        {
            center += rowDirection * definition.spacing * (i - (definition.count - 1) / 2);
        }
        buildWire(context, id + ("wire" ~ i), run, center, definition, wireSize, getWireColor(definition, i));
    }
}

// Builds one wire that starts at the given center.
function buildWire(context is Context, id is Id, run is map, center is Vector, definition is map, wireSize is map, wireColor is map)
{
    const direction = run.frame.zAxis;
    const profile = newSketchOnPlane(context, id + "profile", {
                "sketchPlane" : plane(center, direction, run.frame.xAxis)
            });
    skCircle(profile, "outline", {
                "center" : vector(0, 0) * millimeter,
                "radius" : wireSize.outer / 2
            });
    skSolve(profile);

    if (run.path == undefined)
    {
        opExtrude(context, id + "body", {
                    "entities" : qSketchRegion(id + "profile"),
                    "direction" : direction,
                    "endBound" : BoundingType.BLIND,
                    "endDepth" : run.length
                });
    }
    else
    {
        try
        {
            opSweep(context, id + "body", { "profiles" : qSketchRegion(id + "profile"), "path" : run.path });
        }
        catch
        {
            throw regenError("The wire cannot follow this route. Try wider bends, a thinner wire or fewer wires.");
        }
    }
    opDeleteBodies(context, id + "cleanUp", { "entities" : qCreatedBy(id + "profile", EntityType.BODY) });

    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);
    if (definition.bareEnds)
    {
        addBareEnds(context, id, body, wireSize.core / 2, definition.bareLength);
    }

    // Average density of the copper and its insulation.
    const copperShare = (wireSize.core / wireSize.outer) ^ 2;
    const density = copperShare * COPPER_DENSITY + (1 - copperShare) * INSULATION_DENSITY;

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME,
                "value" : wireColor.name ~ " wire " ~ wireSize.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Insulated copper wire", density * gram / centimeter ^ 3) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : wireColor.value });
    if (definition.bareEnds)
    {
        setProperty(context, {
                    "entities" : qUnion([qCreatedBy(id + "bareStart", EntityType.FACE), qCreatedBy(id + "bareEnd", EntityType.FACE)]),
                    "propertyType" : PropertyType.APPEARANCE,
                    "value" : COPPER_COLOR
                });
    }
}

// Adds a copper cylinder past each end of the wire, and joins everything into one solid.
function addBareEnds(context is Context, id is Id, body is Query, radius is ValueWithUnits, bareLength is ValueWithUnits)
{
    // Read both ends first. The tangent plane at the middle of a round face is at its center, facing outwards.
    const middle = vector(0.5, 0.5);
    const startPlane = evFaceTangentPlane(context, {
                "face" : qCapEntity(id + "body", CapType.START, EntityType.FACE), "parameter" : middle });
    const endPlane = evFaceTangentPlane(context, {
                "face" : qCapEntity(id + "body", CapType.END, EntityType.FACE), "parameter" : middle });

    buildBareEnd(context, id + "bareStart", startPlane, radius, bareLength);
    buildBareEnd(context, id + "bareEnd", endPlane, radius, bareLength);
    opBoolean(context, id + "join", {
                "tools" : qUnion([body, qCreatedBy(id + "bareStart", EntityType.BODY), qCreatedBy(id + "bareEnd", EntityType.BODY)]),
                "operationType" : BooleanOperationType.UNION
            });
}

function buildBareEnd(context is Context, id is Id, endPlane is Plane, radius is ValueWithUnits, bareLength is ValueWithUnits)
{
    fCylinder(context, id, {
                "bottomCenter" : endPlane.origin - endPlane.normal * CORE_OVERLAP * millimeter,
                "topCenter" : endPlane.origin + endPlane.normal * bareLength,
                "radius" : radius
            });
}
