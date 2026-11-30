import { describe, expect, it } from "vitest";
import { mirror, nodeRadius, shortName } from "./pitch";

describe("pitch helpers", () => {
  it("mirrors away shots so they attack the left-hand goal", () => {
    expect(mirror(100, 30)).toEqual([20, 50]);
    expect(mirror(60, 40)).toEqual([60, 40]); // centre spot stays put
  });

  it("scales nodes and shortens names for the pass network", () => {
    expect(nodeRadius(80, 80)).toBeGreaterThan(nodeRadius(20, 80));
    expect(nodeRadius(0, 0)).toBe(1.5); // no divide by zero
    expect(shortName("Caroline Graham Hansen")).toBe("C. Hansen");
    expect(shortName("Marta")).toBe("Marta");
  });
});
