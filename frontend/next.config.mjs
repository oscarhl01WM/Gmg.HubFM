/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  async redirects() {
    return [
      { source: "/users", destination: "/admin/users", permanent: false },
      { source: "/login", destination: "/shared/login", permanent: false },
      { source: "/change-password", destination: "/shared/change-password", permanent: false },
      { source: "/forgot-password", destination: "/shared/forgot-password", permanent: false },
    ];
  },
};

export default nextConfig;

