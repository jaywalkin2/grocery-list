import { type RouteConfig, index, route } from "@react-router/dev/routes";

export default [
  index("routes/dashboard.tsx"),
  route("lists/:id", "routes/list-editor.tsx"),
  route("s/:token", "routes/shared.tsx"),
] satisfies RouteConfig;
