FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Round carbon fiber rods and tubes, with optional holes in the parts that hold them.
//
// One end sits on the selected point, with the rod running towards +Z. "Between two points" instead
// runs the rod from the first selected point to the second, and works out the length.

export enum CarbonRodItem
{
    annotation { "Name" : "Single size" }
    SINGLE,
    annotation { "Name" : "Full set" }
    SET
}

export enum CarbonRodDiameter
{
    annotation { "Name" : "1 mm" }
    D1,
    annotation { "Name" : "1.5 mm" }
    D1_5,
    annotation { "Name" : "2 mm" }
    D2,
    annotation { "Name" : "2.5 mm" }
    D2_5,
    annotation { "Name" : "3 mm" }
    D3,
    annotation { "Name" : "4 mm" }
    D4,
    annotation { "Name" : "5 mm" }
    D5,
    annotation { "Name" : "6 mm" }
    D6,
    annotation { "Name" : "8 mm" }
    D8,
    annotation { "Name" : "10 mm" }
    D10,
    annotation { "Name" : "Custom" }
    CUSTOM
}

export enum CarbonRodLength
{
    annotation { "Name" : "200 mm" }
    L200,
    annotation { "Name" : "400 mm" }
    L400,
    annotation { "Name" : "Custom" }
    CUSTOM,
    annotation { "Name" : "Between two points" }
    POINTS
}

// Diameters in millimeters.
const ROD_DIAMETERS = {
        CarbonRodDiameter.D1 : 1,
        CarbonRodDiameter.D1_5 : 1.5,
        CarbonRodDiameter.D2 : 2,
        CarbonRodDiameter.D2_5 : 2.5,
        CarbonRodDiameter.D3 : 3,
        CarbonRodDiameter.D4 : 4,
        CarbonRodDiameter.D5 : 5,
        CarbonRodDiameter.D6 : 6,
        CarbonRodDiameter.D8 : 8,
        CarbonRodDiameter.D10 : 10
    };

const ROD_SET_DIAMETERS = [1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10];
const ROD_SET_LENGTHS = [200, 400]; // one row for each length
const ROD_SET_GAP = 6; // mm between rods in a row
const ROD_SET_ROW_SPACING = 30; // mm between rows

const CARBON_COLOR = color(0.14, 0.14, 0.15);
const CARBON_DENSITY = 1.6; // g/cm^3

const ROD_DIAMETER_BOUNDS = { (millimeter) : [0.3, 3, 100] } as LengthBoundSpec;
const ROD_LENGTH_BOUNDS = { (millimeter) : [1, 200, 3000] } as LengthBoundSpec;
const ROD_INNER_BOUNDS = { (millimeter) : [0.1, 1.5, 99] } as LengthBoundSpec;
// Added to the rod diameter. The best value depends on the printer: print a test piece first.
const ROD_HOLE_CLEARANCE_BOUNDS = { (millimeter) : [-0.5, 0.2, 5] } as LengthBoundSpec;
// Extra hole depth past both ends of the rod.
const ROD_HOLE_EXTRA_BOUNDS = { (millimeter) : [0, 0, 500] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Carbon rod kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates round carbon fiber rods and tubes, with optional holes in other parts." }
export const carbonRodKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Item", "UIHint" : UIHint.HORIZONTAL_ENUM }
        definition.item is CarbonRodItem;

        if (definition.item == CarbonRodItem.SINGLE)
        {
            annotation { "Name" : "Diameter", "Default" : CarbonRodDiameter.D3 }
            definition.diameter is CarbonRodDiameter;

            if (definition.diameter == CarbonRodDiameter.CUSTOM)
            {
                annotation { "Name" : "Custom diameter" }
                isLength(definition.customDiameter, ROD_DIAMETER_BOUNDS);
            }

            annotation { "Name" : "Length", "Default" : CarbonRodLength.L200 }
            definition.length is CarbonRodLength;

            if (definition.length == CarbonRodLength.CUSTOM)
            {
                annotation { "Name" : "Custom length" }
                isLength(definition.customLength, ROD_LENGTH_BOUNDS);
            }

            annotation { "Name" : "Hollow tube", "Default" : false }
            definition.hollow is boolean;

            if (definition.hollow)
            {
                annotation { "Name" : "Inside diameter" }
                isLength(definition.innerDiameter, ROD_INNER_BOUNDS);
            }
        }

        if (definition.item == CarbonRodItem.SINGLE && definition.length == CarbonRodLength.POINTS)
        {
            annotation { "Name" : "Start and end points", "Filter" : EntityType.VERTEX || BodyType.MATE_CONNECTOR,
                        "MaxNumberOfPicks" : 2 }
            definition.endPoints is Query;
        }
        else
        {
            annotation { "Name" : "Locations (origin if empty)",
                        "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
            definition.locations is Query;

            annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
            definition.flip is boolean;

            annotation { "Name" : "Center on point", "Default" : false }
            definition.centered is boolean;
        }

        if (definition.item == CarbonRodItem.SINGLE)
        {
            annotation { "Name" : "Cut rod holes", "Default" : false }
            definition.cutHoles is boolean;

            if (definition.cutHoles)
            {
                annotation { "Group Name" : "Rod holes", "Driving Parameter" : "cutHoles", "Collapsed By Default" : false }
                {
                    annotation { "Name" : "Parts to cut",
                                "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                    definition.holeTargets is Query;

                    annotation { "Name" : "Hole clearance" }
                    isLength(definition.holeClearance, ROD_HOLE_CLEARANCE_BOUNDS);

                    annotation { "Name" : "Extra depth at each end" }
                    isLength(definition.holeExtraDepth, ROD_HOLE_EXTRA_BOUNDS);
                }
            }
        }
    }
    {
        const single = definition.item == CarbonRodItem.SINGLE;
        const betweenPoints = single && definition.length == CarbonRodLength.POINTS;
        const cutHoles = single && definition.cutHoles;
        if (cutHoles && isQueryEmpty(context, definition.holeTargets))
        {
            throw regenError("Select the parts to cut rod holes in.", ["holeTargets"]);
        }

        var locations;
        var rods;
        if (betweenPoints)
        {
            const span = getRodSpan(context, definition.endPoints);
            locations = [span.cSys];
            rods = [makeSelectedRod(definition, span.length)];
        }
        else
        {
            locations = getRodLocations(context, definition.locations, definition.flip);
            rods = single ? [makeSelectedRod(definition, getRodLength(definition))] : getRodSet();
        }

        var holeTools = [];
        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(rods); j += 1)
            {
                const rod = rods[j];
                const rodId = id + ("location" ~ i) + ("rod" ~ j);
                const isCentered = !betweenPoints && definition.centered;
                const startZ = isCentered ? -rod.length / 2 : 0 * millimeter;
                var cSys = locations[i];
                cSys.origin = toWorld(cSys, vector(rod.x, rod.y, startZ));
                buildRod(context, rodId, rod, cSys);

                if (cutHoles)
                {
                    const extra = definition.holeExtraDepth;
                    buildRodCylinder(context, rodId + "holeTool", cSys,
                        (rod.diameter + definition.holeClearance) / 2, -extra, rod.length + extra);
                    holeTools = append(holeTools, qCreatedBy(rodId + "holeTool", EntityType.BODY));
                }
            }
        }

        if (cutHoles)
        {
            cutRodHoles(context, id, qUnion(holeTools), definition.holeTargets);
        }

        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : single ? rods[0].name : "Carbon rod set" });
    }, { "hollow" : false, "centered" : false, "cutHoles" : false });

function getRodLength(definition is map) returns ValueWithUnits
{
    if (definition.length == CarbonRodLength.CUSTOM)
    {
        return definition.customLength;
    }
    return (definition.length == CarbonRodLength.L400 ? 400 : 200) * millimeter;
}

function makeSelectedRod(definition is map, length is ValueWithUnits) returns map
{
    const diameter = definition.diameter == CarbonRodDiameter.CUSTOM ?
        definition.customDiameter : ROD_DIAMETERS[definition.diameter] * millimeter;
    if (definition.cutHoles && diameter + definition.holeClearance < 0.1 * millimeter)
    {
        throw regenError("The hole clearance is too small for this rod.", ["holeClearance"]);
    }
    if (!definition.hollow)
    {
        return makeRod(diameter, undefined, length, 0 * millimeter, 0 * millimeter);
    }
    if (definition.innerDiameter > diameter - 0.1 * millimeter)
    {
        throw regenError("The inside diameter must be smaller than the outside diameter.", ["innerDiameter"]);
    }
    return makeRod(diameter, definition.innerDiameter, length, 0 * millimeter, 0 * millimeter);
}

// Every listed diameter, with a row for each length.
function getRodSet() returns array
{
    var rods = [];
    for (var row = 0; row < size(ROD_SET_LENGTHS); row += 1)
    {
        var left = 0;
        for (var diameter in ROD_SET_DIAMETERS)
        {
            rods = append(rods, makeRod(diameter * millimeter, undefined, ROD_SET_LENGTHS[row] * millimeter,
                        (left + diameter / 2) * millimeter, -row * ROD_SET_ROW_SPACING * millimeter));
            left += diameter + ROD_SET_GAP;
        }
    }
    return rods;
}

// "innerDiameter" is undefined for solid rods.
function makeRod(diameter is ValueWithUnits, innerDiameter, length is ValueWithUnits, x is ValueWithUnits, y is ValueWithUnits) returns map
{
    var sizeName = "" ~ roundToPrecision(diameter / millimeter, 2);
    if (innerDiameter != undefined)
    {
        sizeName = sizeName ~ "/" ~ roundToPrecision(innerDiameter / millimeter, 2);
    }
    return {
            "diameter" : diameter, "innerDiameter" : innerDiameter, "length" : length, "x" : x, "y" : y,
            "name" : (innerDiameter == undefined ? "Carbon rod " : "Carbon tube ") ~ sizeName ~
                " x " ~ roundToPrecision(length / millimeter, 2)
        };
}

// Returns the length and coordinate system of a rod between the two selected points.
function getRodSpan(context is Context, selection is Query) returns map
{
    var points = [];
    for (var entity in evaluateQuery(context, selection))
    {
        const isPoint = isQueryEmpty(context, qBodyType(entity, BodyType.MATE_CONNECTOR));
        points = append(points, isPoint ?
                evVertexPoint(context, { "vertex" : entity }) :
                evMateConnector(context, { "mateConnector" : entity }).origin);
    }
    if (size(points) != 2)
    {
        throw regenError("Select a start point and an end point for the rod.", ["endPoints"]);
    }

    const direction = points[1] - points[0];
    const length = norm(direction);
    if (length < 0.1 * millimeter)
    {
        throw regenError("The two points are in the same place.", ["endPoints"]);
    }
    return { "length" : length, "cSys" : coordSystem(points[0], perpendicularVector(direction), normalize(direction)) };
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getRodLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Builds one rod or tube and sets its properties.
function buildRod(context is Context, id is Id, rod is map, cSys is CoordSystem)
{
    buildRodCylinder(context, id + "body", cSys, rod.diameter / 2, 0 * millimeter, rod.length);
    const body = qBodyType(qCreatedBy(id + "body", EntityType.BODY), BodyType.SOLID);

    if (rod.innerDiameter != undefined)
    {
        buildRodCylinder(context, id + "bore", cSys, rod.innerDiameter / 2, -1 * millimeter, rod.length + 1 * millimeter);
        opBoolean(context, id + "boreCut", {
                    "tools" : qCreatedBy(id + "bore", EntityType.BODY),
                    "targets" : body,
                    "operationType" : BooleanOperationType.SUBTRACTION
                });
    }

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : rod.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : CARBON_COLOR });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Carbon fiber", CARBON_DENSITY * gram / centimeter ^ 3) });
}

// Builds a cylinder around the Z axis of a coordinate system, between two heights.
function buildRodCylinder(context is Context, id is Id, cSys is CoordSystem, radius is ValueWithUnits,
    startZ is ValueWithUnits, endZ is ValueWithUnits)
{
    fCylinder(context, id, {
                "bottomCenter" : cSys.origin + cSys.zAxis * startZ,
                "topCenter" : cSys.origin + cSys.zAxis * endZ,
                "radius" : radius
            });
}

// Subtracts all the hole cylinders, and warns if they missed the selected parts.
function cutRodHoles(context is Context, id is Id, tools is Query, targets is Query)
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
