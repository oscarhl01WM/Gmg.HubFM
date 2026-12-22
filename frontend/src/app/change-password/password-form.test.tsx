import { renderToStaticMarkup } from "react-dom/server";
import { ChangePasswordForm } from "./password-form";

jest.mock("next/navigation", () => ({ useRouter: () => ({ push: jest.fn(), refresh: jest.fn() }) }));

it("does not enable password submission before hydration", () => {
  const html = renderToStaticMarkup(<ChangePasswordForm />);
  const container = document.createElement("div");
  container.innerHTML = html;
  const form = container.querySelector("form");
  expect(form).toHaveAttribute("method", "post");
  expect(form).toHaveAttribute("action", "/change-password");
  expect(form?.querySelector('button[type="submit"]')).toBeDisabled();
});
