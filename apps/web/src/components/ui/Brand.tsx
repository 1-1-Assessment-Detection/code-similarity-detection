import logo from '../../assets/logo.svg'
import styles from './Brand.module.css'

/** `alt` để trống khi logo đứng cạnh chữ "CSD". */
export function Logo({ alt = '' }: { alt?: string }) {
  return <img src={logo} alt={alt} className={styles.logo} />
}

export function Brand({ tagline }: { tagline?: string }) {
  return (
    <div className={styles.brand}>
      <Logo />
      <div>
        <p className={styles.name}>CSD</p>
        {tagline && <p className={styles.tagline}>{tagline}</p>}
      </div>
    </div>
  )
}
