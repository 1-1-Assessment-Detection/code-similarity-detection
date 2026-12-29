import { Button } from '../../components/ui/Button'

export function SubmitButton({ pending, children }: { pending: boolean; children: string }) {
  return (
    <Button type="submit" size="lg" disabled={pending} icon={pending ? 'loader-circle' : undefined}>
      {children}
    </Button>
  )
}
