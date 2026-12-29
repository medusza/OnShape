FeatureScript 2960;
import(path : "onshape/std/common.fs", version : "2960.0");

// Round batteries: household (AA, AAA...), lithium (CR123A, 18650...) and coin cells (CR2032...).
//
// Standing batteries have the selected point at the center of the bottom face and run towards +Z.
// The positive end is at the top, except on coin cells, where the wide positive side is at the bottom.
// Lying batteries rest on the selected point, with their length along Y. Rows of batteries run along X.

export enum BatteryFamily
{
    annotation { "Name" : "Household" }
    HOUSEHOLD,
    annotation { "Name" : "Lithium" }
    LITHIUM,
    annotation { "Name" : "Coin" }
    COIN,
    annotation { "Name" : "Full set" }
    SET
}

export enum HouseholdBattery
{
    annotation { "Name" : "AAAA" }
    AAAA,
    annotation { "Name" : "AAA" }
    AAA,
    annotation { "Name" : "AA" }
    AA,
    annotation { "Name" : "C" }
    C,
    annotation { "Name" : "D" }
    D
}

export enum LithiumBattery
{
    annotation { "Name" : "CR2" }
    CR2,
    annotation { "Name" : "CR123A" }
    CR123A,
    annotation { "Name" : "14500" }
    B14500,
    annotation { "Name" : "16340" }
    B16340,
    annotation { "Name" : "18350" }
    B18350,
    annotation { "Name" : "18650" }
    B18650,
    annotation { "Name" : "21700" }
    B21700,
    annotation { "Name" : "26650" }
    B26650
}

export enum CoinBattery
{
    annotation { "Name" : "LR44" }
    LR44,
    annotation { "Name" : "CR1220" }
    CR1220,
    annotation { "Name" : "CR1632" }
    CR1632,
    annotation { "Name" : "CR2016" }
    CR2016,
    annotation { "Name" : "CR2025" }
    CR2025,
    annotation { "Name" : "CR2032" }
    CR2032,
    annotation { "Name" : "CR2450" }
    CR2450
}

export enum BatteryPosition
{
    annotation { "Name" : "Standing" }
    STANDING,
    annotation { "Name" : "Lying down" }
    LYING
}

// Typical sizes in millimeters and weights in grams. "length" is the total, including the positive contact.
const HOUSEHOLD_SIZES = {
        HouseholdBattery.AAAA : { "name" : "AAAA", "diameter" : 8.3, "length" : 42.5, "contact" : 3.5, "contactHeight" : 0.8, "mass" : 6.5 },
        HouseholdBattery.AAA : { "name" : "AAA", "diameter" : 10.5, "length" : 44.5, "contact" : 3.8, "contactHeight" : 0.8, "mass" : 11.5 },
        HouseholdBattery.AA : { "name" : "AA", "diameter" : 14.5, "length" : 50.5, "contact" : 5.5, "contactHeight" : 1, "mass" : 23 },
        HouseholdBattery.C : { "name" : "C", "diameter" : 26.2, "length" : 50, "contact" : 7.5, "contactHeight" : 1.5, "mass" : 66 },
        HouseholdBattery.D : { "name" : "D", "diameter" : 34.2, "length" : 61.5, "contact" : 9.5, "contactHeight" : 1.5, "mass" : 140 }
    };

// Rechargeable cells are flat top and unprotected. Protected cells are usually 2 to 5 mm longer.
const LITHIUM_SIZES = {
        LithiumBattery.CR2 : { "name" : "CR2", "diameter" : 15.6, "length" : 27, "contact" : 6, "contactHeight" : 0.8, "mass" : 11 },
        LithiumBattery.CR123A : { "name" : "CR123A", "diameter" : 17, "length" : 34.5, "contact" : 6.5, "contactHeight" : 1, "mass" : 17 },
        LithiumBattery.B14500 : { "name" : "14500", "diameter" : 14.2, "length" : 50, "contact" : 7, "contactHeight" : 0.2, "mass" : 20 },
        LithiumBattery.B16340 : { "name" : "16340", "diameter" : 16.5, "length" : 34, "contact" : 8, "contactHeight" : 0.2, "mass" : 17 },
        LithiumBattery.B18350 : { "name" : "18350", "diameter" : 18.3, "length" : 35, "contact" : 9, "contactHeight" : 0.2, "mass" : 25 },
        LithiumBattery.B18650 : { "name" : "18650", "diameter" : 18.5, "length" : 65.2, "contact" : 9, "contactHeight" : 0.2, "mass" : 46 },
        LithiumBattery.B21700 : { "name" : "21700", "diameter" : 21.2, "length" : 70.2, "contact" : 11, "contactHeight" : 0.2, "mass" : 69 },
        LithiumBattery.B26650 : { "name" : "26650", "diameter" : 26.5, "length" : 65.4, "contact" : 13, "contactHeight" : 0.2, "mass" : 90 }
    };

const COIN_SIZES = {
        CoinBattery.LR44 : { "name" : "LR44", "diameter" : 11.6, "length" : 5.4, "mass" : 1.9 },
        CoinBattery.CR1220 : { "name" : "CR1220", "diameter" : 12.5, "length" : 2, "mass" : 0.8 },
        CoinBattery.CR1632 : { "name" : "CR1632", "diameter" : 16, "length" : 3.2, "mass" : 1.9 },
        CoinBattery.CR2016 : { "name" : "CR2016", "diameter" : 20, "length" : 1.6, "mass" : 1.8 },
        CoinBattery.CR2025 : { "name" : "CR2025", "diameter" : 20, "length" : 2.5, "mass" : 2.5 },
        CoinBattery.CR2032 : { "name" : "CR2032", "diameter" : 20, "length" : 3.2, "mass" : 3 },
        CoinBattery.CR2450 : { "name" : "CR2450", "diameter" : 24.5, "length" : 5, "mass" : 6.3 }
    };

// Details for appearance. They do not change the overall size.
const BASE_HEIGHT = 0.2; // mm, negative contact
const BASE_DIAMETER = 0.75; // fraction of the battery diameter
const BAND_INSET = 0.05; // mm that the band at the positive end is smaller in radius than the wrap
const HOUSEHOLD_BAND = 0.25; // fraction of the length
const LITHIUM_BAND = 1; // mm
const COIN_CAN_HEIGHT = 0.75; // fraction of the thickness
const COIN_CAP_DIAMETER = 0.86; // fraction of the diameter
const BUTTON_HEIGHT = 1.5; // mm added by a button top
const BUTTON_DIAMETER = 0.35; // fraction of the diameter

const BATTERY_SET_GAP = 6; // mm between batteries in the full set

const HOUSEHOLD_WRAP_COLOR = color(0.16, 0.16, 0.17);
const HOUSEHOLD_BAND_COLOR = color(0.78, 0.52, 0.25);
const LITHIUM_WRAP_COLOR = color(0.12, 0.4, 0.72);
const LITHIUM_BAND_COLOR = color(0.93, 0.93, 0.93);
const METAL_COLOR = color(0.8, 0.8, 0.82);

const BATTERY_DIAMETER_BOUNDS = { (millimeter) : [3, 18.5, 100] } as LengthBoundSpec;
const BATTERY_LENGTH_BOUNDS = { (millimeter) : [1, 65, 300] } as LengthBoundSpec;
const BATTERY_COUNT_BOUNDS = { (unitless) : [1, 1, 50] } as IntegerBoundSpec;
// Space between neighboring batteries in a row.
const BATTERY_GAP_BOUNDS = { (millimeter) : [0, 1, 200] } as LengthBoundSpec;
// Gap added on every side of the battery. The best value depends on the printer.
const BATTERY_POCKET_CLEARANCE_BOUNDS = { (millimeter) : [0, 0.3, 10] } as LengthBoundSpec;
// Extra pocket length at each end, for springs and contacts.
const BATTERY_CONTACT_SPACE_BOUNDS = { (millimeter) : [0, 0, 50] } as LengthBoundSpec;

annotation { "Feature Type Name" : "Round battery kit",
        "Feature Name Template" : "#itemName",
        "Feature Type Description" : "Creates AA, AAA, C, D, CR123A, 18650, coin and other round batteries, with optional pockets." }
export const roundBatteryKit = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Type" }
        definition.family is BatteryFamily;

        if (definition.family == BatteryFamily.HOUSEHOLD)
        {
            annotation { "Name" : "Size", "Default" : HouseholdBattery.AA }
            definition.household is HouseholdBattery;
        }
        else if (definition.family == BatteryFamily.LITHIUM)
        {
            annotation { "Name" : "Size", "Default" : LithiumBattery.B18650 }
            definition.lithium is LithiumBattery;

            if (definition.lithium != LithiumBattery.CR2 && definition.lithium != LithiumBattery.CR123A)
            {
                annotation { "Name" : "Button top (adds 1.5 mm)", "Default" : false }
                definition.buttonTop is boolean;
            }
        }
        else if (definition.family == BatteryFamily.COIN)
        {
            annotation { "Name" : "Size", "Default" : CoinBattery.CR2032 }
            definition.coin is CoinBattery;
        }

        if (definition.family != BatteryFamily.SET)
        {
            annotation { "Name" : "Custom dimensions", "Default" : false }
            definition.customSize is boolean;

            if (definition.customSize)
            {
                annotation { "Name" : "Diameter" }
                isLength(definition.diameter, BATTERY_DIAMETER_BOUNDS);

                annotation { "Name" : "Length" }
                isLength(definition.length, BATTERY_LENGTH_BOUNDS);
            }

            annotation { "Name" : "Position", "Default" : BatteryPosition.STANDING, "UIHint" : UIHint.HORIZONTAL_ENUM }
            definition.position is BatteryPosition;

            annotation { "Name" : "Batteries in a row" }
            isInteger(definition.count, BATTERY_COUNT_BOUNDS);

            annotation { "Name" : "Gap between batteries" }
            isLength(definition.gap, BATTERY_GAP_BOUNDS);

            annotation { "Name" : "Alternate direction", "Default" : false }
            definition.alternate is boolean;
        }

        annotation { "Name" : "Locations (origin if empty)",
                    "Filter" : (EntityType.VERTEX && SketchObject.YES) || BodyType.MATE_CONNECTOR }
        definition.locations is Query;

        annotation { "Name" : "Flip direction", "UIHint" : UIHint.OPPOSITE_DIRECTION }
        definition.flip is boolean;

        if (definition.family != BatteryFamily.SET)
        {
            annotation { "Name" : "Cut battery pockets", "Default" : false }
            definition.cutPockets is boolean;

            if (definition.cutPockets)
            {
                annotation { "Group Name" : "Battery pockets", "Driving Parameter" : "cutPockets", "Collapsed By Default" : false }
                {
                    annotation { "Name" : "Parts to cut",
                                "Filter" : EntityType.BODY && BodyType.SOLID && ModifiableEntityOnly.YES }
                    definition.pocketTargets is Query;

                    annotation { "Name" : "Clearance per side" }
                    isLength(definition.pocketClearance, BATTERY_POCKET_CLEARANCE_BOUNDS);

                    annotation { "Name" : "Extra space at each end" }
                    isLength(definition.contactSpace, BATTERY_CONTACT_SPACE_BOUNDS);
                }
            }
        }
    }
    {
        const cutPockets = definition.family != BatteryFamily.SET && definition.cutPockets;
        if (cutPockets && isQueryEmpty(context, definition.pocketTargets))
        {
            throw regenError("Select the parts to cut battery pockets in.", ["pocketTargets"]);
        }

        const locations = getBatteryLocations(context, definition.locations, definition.flip);
        const batteries = getBatteryList(definition);
        var pocketTools = [];

        for (var i = 0; i < size(locations); i += 1)
        {
            for (var j = 0; j < size(batteries); j += 1)
            {
                const battery = batteries[j];
                const batteryId = id + ("location" ~ i) + ("battery" ~ j);
                const placement = toWorld(locations[i]) * getBatteryTransform(battery);
                buildBattery(context, batteryId, battery, placement);

                if (cutPockets)
                {
                    buildBatteryPocketTool(context, batteryId + "pocketTool", battery, placement, definition);
                    pocketTools = append(pocketTools, qCreatedBy(batteryId + "pocketTool", EntityType.BODY));
                }
            }
        }

        if (cutPockets)
        {
            cutBatteryPockets(context, id, qUnion(pocketTools), definition.pocketTargets);
        }

        var itemName = "Round battery set";
        if (definition.family != BatteryFamily.SET)
        {
            itemName = (definition.count > 1 ? definition.count ~ " x " : "") ~ batteries[0].name;
        }
        setFeatureComputedParameter(context, id, { "name" : "itemName", "value" : itemName });
    }, { "customSize" : false, "buttonTop" : false, "alternate" : false, "cutPockets" : false });

// Returns the batteries to build at each location. All numbers are in millimeters.
function getBatteryList(definition is map) returns array
{
    if (definition.family == BatteryFamily.SET)
    {
        return getBatterySet();
    }

    const battery = getSelectedBattery(definition);
    const pitch = battery.diameter + definition.gap / millimeter;
    var batteries = [];
    for (var i = 0; i < definition.count; i += 1)
    {
        var next = battery;
        next.x = (i - (definition.count - 1) / 2) * pitch;
        next.lying = definition.position == BatteryPosition.LYING;
        next.reversed = definition.alternate && i % 2 == 1;
        batteries = append(batteries, next);
    }
    return batteries;
}

// One of each size, standing in a row.
function getBatterySet() returns array
{
    var all = [];
    for (var entry in HOUSEHOLD_SIZES)
    {
        all = append(all, makeBattery(BatteryFamily.HOUSEHOLD, entry.value));
    }
    for (var entry in LITHIUM_SIZES)
    {
        all = append(all, makeBattery(BatteryFamily.LITHIUM, entry.value));
    }
    for (var entry in COIN_SIZES)
    {
        all = append(all, makeBattery(BatteryFamily.COIN, entry.value));
    }

    var left = 0;
    for (var i = 0; i < size(all); i += 1)
    {
        all[i].x = left + all[i].diameter / 2;
        left += all[i].diameter + BATTERY_SET_GAP;
    }
    return all;
}

function makeBattery(family is BatteryFamily, dims is map) returns map
{
    var battery = dims;
    battery.family = family;
    battery.density = dims.mass / (PI * (dims.diameter / 2) ^ 2 * dims.length); // g/mm^3
    battery.x = 0;
    battery.lying = false;
    battery.reversed = false;
    return battery;
}

// Looks up the selected size, then applies the custom dimensions and button top.
function getSelectedBattery(definition is map) returns map
{
    var dims;
    if (definition.family == BatteryFamily.HOUSEHOLD)
    {
        dims = HOUSEHOLD_SIZES[definition.household];
    }
    else if (definition.family == BatteryFamily.LITHIUM)
    {
        dims = LITHIUM_SIZES[definition.lithium];
    }
    else
    {
        dims = COIN_SIZES[definition.coin];
    }
    var battery = makeBattery(definition.family, dims);

    if (definition.customSize)
    {
        const diameter = roundToPrecision(definition.diameter / millimeter, 3);
        const length = roundToPrecision(definition.length / millimeter, 3);
        if (definition.family != BatteryFamily.COIN)
        {
            if (length < 10)
            {
                throw regenError("This type of battery must be at least 10 mm long.", ["length"]);
            }
            battery.contact = battery.contact * diameter / battery.diameter;
        }
        battery.diameter = diameter;
        battery.length = length;
        battery.name = battery.name ~ " custom " ~ diameter ~ " x " ~ length;
    }

    if (definition.family == BatteryFamily.LITHIUM && definition.buttonTop &&
        definition.lithium != LithiumBattery.CR2 && definition.lithium != LithiumBattery.CR123A)
    {
        battery.contact = battery.diameter * BUTTON_DIAMETER;
        battery.contactHeight = battery.contactHeight + BUTTON_HEIGHT;
        battery.length = battery.length + BUTTON_HEIGHT;
        battery.name = battery.name ~ " button top";
    }
    return battery;
}

// Converts the selected sketch points and mate connectors to coordinate systems.
function getBatteryLocations(context is Context, selection is Query, flip is boolean) returns array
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

// Moves a battery from the world origin, where it stands on its bottom face, to its place at a location.
function getBatteryTransform(battery is map) returns Transform
{
    var result = transform(vector(battery.x, 0, 0) * millimeter);
    if (battery.lying)
    {
        // Turn the top towards +Y, and lift the battery so it rests on the point.
        result = result * transform(vector(0, -battery.length / 2, battery.diameter / 2) * millimeter) *
            rotationAround(line(WORLD_ORIGIN, X_DIRECTION), -90 * degree);
    }
    if (battery.reversed)
    {
        // Swap the two ends without moving the battery.
        result = result * rotationAround(line(vector(0, 0, battery.length / 2) * millimeter, X_DIRECTION), 180 * degree);
    }
    return result;
}

// Builds one battery at the world origin, moves it into place and sets its properties.
function buildBattery(context is Context, id is Id, battery is map, placement is Transform)
{
    // Each piece keeps its own color after they are joined into one solid.
    const pieces = battery.family == BatteryFamily.COIN ?
        buildCoinPieces(context, id, battery) : buildCylinderPieces(context, id, battery);

    var bodies = [];
    for (var piece in pieces)
    {
        bodies = append(bodies, qCreatedBy(piece.id, EntityType.BODY));
    }
    const body = qBodyType(qUnion(bodies), BodyType.SOLID);
    opBoolean(context, id + "join", { "tools" : body, "operationType" : BooleanOperationType.UNION });
    opTransform(context, id + "place", { "bodies" : body, "transform" : placement });

    setProperty(context, { "entities" : body, "propertyType" : PropertyType.NAME, "value" : "Battery " ~ battery.name });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.MATERIAL,
                "value" : material("Battery cell", battery.density * gram / millimeter ^ 3) });
    setProperty(context, { "entities" : body, "propertyType" : PropertyType.APPEARANCE, "value" : pieces[0].color });
    for (var i = 1; i < size(pieces); i += 1)
    {
        setProperty(context, { "entities" : qCreatedBy(pieces[i].id, EntityType.FACE),
                    "propertyType" : PropertyType.APPEARANCE, "value" : pieces[i].color });
    }
}

// Builds the wrap, positive band and both contacts. Returns the id and color of each piece.
function buildCylinderPieces(context is Context, id is Id, battery is map) returns array
{
    const household = battery.family == BatteryFamily.HOUSEHOLD;
    const radius = battery.diameter / 2;
    const shoulder = battery.length - battery.contactHeight;
    const bandStart = shoulder - (household ? battery.length * HOUSEHOLD_BAND : LITHIUM_BAND);
    const edge = min(0.5, radius * 0.2);

    buildDisc(context, id + "wrap", radius, BASE_HEIGHT, bandStart);
    roundDiscEdge(context, id + "wrapEdge", id + "wrap", BASE_HEIGHT, edge);
    buildDisc(context, id + "band", radius - BAND_INSET, bandStart, shoulder);
    roundDiscEdge(context, id + "bandEdge", id + "band", shoulder, edge);
    buildDisc(context, id + "positive", battery.contact / 2, shoulder, battery.length);
    buildDisc(context, id + "negative", radius * BASE_DIAMETER, 0, BASE_HEIGHT);

    return [
            { "id" : id + "wrap", "color" : household ? HOUSEHOLD_WRAP_COLOR : LITHIUM_WRAP_COLOR },
            { "id" : id + "band", "color" : household ? HOUSEHOLD_BAND_COLOR : LITHIUM_BAND_COLOR },
            { "id" : id + "bandEdge", "color" : household ? HOUSEHOLD_BAND_COLOR : LITHIUM_BAND_COLOR },
            { "id" : id + "positive", "color" : METAL_COLOR },
            { "id" : id + "negative", "color" : METAL_COLOR }
        ];
}

// Builds the wide positive can and the smaller negative cap on top of it.
function buildCoinPieces(context is Context, id is Id, battery is map) returns array
{
    const radius = battery.diameter / 2;
    const canHeight = battery.length * COIN_CAN_HEIGHT;
    buildDisc(context, id + "can", radius, 0, canHeight);
    roundDiscEdge(context, id + "canEdge", id + "can", 0, min(0.4, canHeight * 0.25));
    buildDisc(context, id + "cap", radius * COIN_CAP_DIAMETER, canHeight, battery.length);
    return [
            { "id" : id + "can", "color" : METAL_COLOR },
            { "id" : id + "cap", "color" : METAL_COLOR }
        ];
}

// Builds a cylinder around the Z axis between two heights. All sizes are in millimeters.
function buildDisc(context is Context, id is Id, radius is number, startZ is number, endZ is number)
{
    fCylinder(context, id, {
                "bottomCenter" : vector(0, 0, startZ) * millimeter,
                "topCenter" : vector(0, 0, endZ) * millimeter,
                "radius" : radius * millimeter
            });
}

// Rounds the edge of a cylinder at the given height.
function roundDiscEdge(context is Context, id is Id, discId is Id, z is number, radius is number)
{
    opFillet(context, id, {
                "entities" : qCoincidesWithPlane(qCreatedBy(discId, EntityType.EDGE),
                    plane(vector(0, 0, z) * millimeter, Z_DIRECTION)),
                "radius" : radius * millimeter
            });
}

// Builds the shape that will be subtracted for one battery pocket.
function buildBatteryPocketTool(context is Context, id is Id, battery is map, placement is Transform, definition is map)
{
    const clearance = definition.pocketClearance / millimeter;
    const endSpace = clearance + definition.contactSpace / millimeter;
    const radius = battery.diameter / 2 + clearance;
    buildDisc(context, id + "round", radius, -endSpace, battery.length + endSpace);

    if (battery.lying)
    {
        // Open one side of the pocket so the battery can drop in: the side away from the selected point,
        // or the side of the selected point when the direction is flipped into a part.
        // A lying battery has its local -Y side on top, and reversed batteries are upside down.
        const openSide = definition.flip == battery.reversed ? -1 : 1;
        fCuboid(context, id + "opening", {
                    "corner1" : vector(-radius, 0, -endSpace) * millimeter,
                    "corner2" : vector(radius, openSide * radius, battery.length + endSpace) * millimeter
                });
        opBoolean(context, id + "join", {
                    "tools" : qUnion([qCreatedBy(id + "round", EntityType.BODY), qCreatedBy(id + "opening", EntityType.BODY)]),
                    "operationType" : BooleanOperationType.UNION
                });
    }

    opTransform(context, id + "place", {
                "bodies" : qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID),
                "transform" : placement
            });
}

// Subtracts all the pocket shapes, and warns if they missed the selected parts.
function cutBatteryPockets(context is Context, id is Id, tools is Query, targets is Query)
{
    const volumeBefore = evVolume(context, { "entities" : targets });
    opBoolean(context, id + "pocketCut", {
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
