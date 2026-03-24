interface LogoProps {
  collapsed?: boolean
}

export function Logo({ collapsed = false }: LogoProps) {
  if (collapsed) {
    return (
      <div className="flex h-12 w-12 items-center justify-center rounded-full bg-brand">
        <span className="text-lg font-bold text-black">LL</span>
      </div>
    )
  }

  return (
    <img
      src="/last_link_logo.svg"
      alt="Last Link"
      className="h-10 brightness-0 invert"
    />
  )
}
