import test from "node:test";
import assert from "node:assert/strict";
import { matches, interval, overlaps, visibleBookings } from "../src/domain.js";
const f = { id: 1, sport: "Tennis", location: "București", ownerId: 3 };
const b = {
  fieldId: 1,
  customerId: 2,
  startsAt: "2035-01-01T10:00Z",
  endsAt: "2035-01-01T12:00Z",
};
test("Romanian location search", () =>
  assert.ok(matches(f, "Tennis", " bucuresti ")));
test("sport filter", () => assert.equal(matches(f, "Padel", ""), false));
test("cancelled bookings free the slot", () =>
  assert.equal(overlaps({ ...b, status: "Cancelled" }, b), false));
test("reject overlaps but allow adjacent slots", () => {
  assert.ok(overlaps(b, b));
  assert.equal(overlaps(b, { ...b, startsAt: b.endsAt }), false);
});
test("reject reversed interval", () =>
  assert.throws(() => interval("2099-01-01", "14:00", "13:00")));
test("customers see only their own bookings", () =>
  assert.deepEqual(
    visibleBookings([b], [f], { role: "Customer", userId: 3 }),
    [],
  ));
test("owners see their fields only", () =>
  assert.deepEqual(
    visibleBookings([b, { ...b, fieldId: 2 }], [f], {
      role: "Owner",
      userId: 3,
    }),
    [b],
  ));
