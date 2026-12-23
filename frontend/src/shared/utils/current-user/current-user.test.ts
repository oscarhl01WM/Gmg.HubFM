import { getCurrentUser } from "./current-user";

it("provides a mock admin only in development and tests", () => {
  expect(getCurrentUser("development")).toEqual({ role: "admin" });
  expect(getCurrentUser("test")).toEqual({ role: "admin" });
  expect(getCurrentUser("production")).toBeNull();
});
